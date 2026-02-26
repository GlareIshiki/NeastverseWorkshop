"""
BGM/SEの音量正規化ツール（LUFS基準）
ffmpeg(wav変換+ノーマライズ) → oggenc2(ogg変換)

Unity FMODと互換性のあるoggファイルを生成するため、
ffmpegのlibvorbisではなくoggenc2を使用。

並列処理対応で高速変換。
"""
import argparse
import datetime
import json
import os
import shutil
import subprocess
import sys
import threading
from concurrent.futures import ThreadPoolExecutor, as_completed
from pathlib import Path

SCRIPT_DIR = Path(__file__).parent
PROJECT_ROOT = SCRIPT_DIR.parent.parent  # Bin/AudioNormalize → Neastverse
OGGENC = SCRIPT_DIR / "oggenc2.exe"

# デフォルトはプロジェクトルートからの相対パス
DEFAULT_INPUT_DIR = PROJECT_ROOT / "Assets" / "Resources" / "Audio"
DEFAULT_BACKUP_DIR = SCRIPT_DIR / "bk"
SUPPORTED_EXTS = {".wav", ".ogg", ".mp3"}
DEFAULT_OUTPUT_EXT = ".ogg"
DEFAULT_OUTPUT_SUFFIX = "_norm"
OGG_QUALITY = 4  # 0-10, higher = better quality, larger file
DEFAULT_WORKERS = 4  # 並列処理数

# スレッドセーフな出力用ロック
print_lock = threading.Lock()


def safe_print(*args, **kwargs):
    with print_lock:
        print(*args, **kwargs)


def run(cmd: list[str]) -> subprocess.CompletedProcess:
    return subprocess.run(
        cmd,
        stdout=subprocess.PIPE,
        stderr=subprocess.STDOUT,
        text=True,
        encoding="utf-8",
        errors="replace",
    )


def detect_target_lufs(path: Path, bgm_target: float, se_target: float, default_target: float) -> float:
    lower = str(path).lower()
    if "bgm" in lower:
        return bgm_target
    if "se" in lower or "sfx" in lower:
        return se_target
    return default_target


def normalize_output_ext(ext: str) -> str:
    if not ext:
        return DEFAULT_OUTPUT_EXT
    if not ext.startswith("."):
        ext = f".{ext}"
    return ext.lower()


def normalize_output_suffix(suffix: str) -> str:
    if not suffix:
        return ""
    if not suffix.startswith("_"):
        suffix = f"_{suffix}"
    return suffix


def is_already_normalized(path: Path, suffix: str) -> bool:
    if not suffix:
        return False
    return path.stem.endswith(suffix)


def analyze_loudness(input_path: Path, target_i: float, target_tp: float, target_lra: float) -> dict:
    cmd = [
        "ffmpeg",
        "-hide_banner",
        "-i",
        str(input_path),
        "-af",
        f"loudnorm=I={target_i}:TP={target_tp}:LRA={target_lra}:print_format=json",
        "-f",
        "null",
        "-"
    ]
    result = run(cmd)
    output = result.stdout
    start = output.find("{")
    end = output.rfind("}")
    if start == -1 or end == -1 or end <= start:
        raise RuntimeError(f"Loudness analysis failed for {input_path}")
    json_text = output[start : end + 1]
    return json.loads(json_text)


def normalize_to_wav(input_path: Path, output_wav: Path, target_i: float, target_tp: float, target_lra: float) -> None:
    """入力ファイルを正規化してwavに出力（2パス処理）"""
    analysis = analyze_loudness(input_path, target_i, target_tp, target_lra)
    measured_i = analysis.get("input_i")
    measured_tp = analysis.get("input_tp")
    measured_lra = analysis.get("input_lra")
    measured_thresh = analysis.get("input_thresh")
    offset = analysis.get("target_offset")

    use_two_pass = True
    for value in (measured_i, measured_tp, measured_lra, measured_thresh, offset):
        if value is None:
            use_two_pass = False
            break
        if isinstance(value, str) and "inf" in value:
            use_two_pass = False
            break

    if use_two_pass:
        af = (
            "loudnorm="
            f"I={target_i}:TP={target_tp}:LRA={target_lra}:"
            f"measured_I={measured_i}:measured_TP={measured_tp}:"
            f"measured_LRA={measured_lra}:measured_thresh={measured_thresh}:"
            f"offset={offset}:linear=true:print_format=summary"
        )
    else:
        af = f"loudnorm=I={target_i}:TP={target_tp}:LRA={target_lra}:print_format=summary"

    cmd = [
        "ffmpeg",
        "-hide_banner",
        "-y",
        "-i", str(input_path),
        "-af", af,
        "-ar", "44100",
        "-ac", "2",
        "-c:a", "pcm_s16le",
        str(output_wav),
    ]
    result = run(cmd)
    if result.returncode != 0:
        raise RuntimeError(f"Normalization failed for {input_path}\n{result.stdout}")


def wav_to_ogg(input_wav: Path, output_ogg: Path) -> None:
    """wavをoggに変換（oggenc2使用）"""
    cmd = [
        str(OGGENC),
        "-q", str(OGG_QUALITY),
        "-o", str(output_ogg),
        str(input_wav),
    ]
    result = run(cmd)
    if result.returncode != 0:
        raise RuntimeError(f"OGG encoding failed\n{result.stdout}")


def wav_to_mp3(input_wav: Path, output_mp3: Path) -> None:
    """wavをmp3に変換"""
    cmd = [
        "ffmpeg",
        "-hide_banner",
        "-y",
        "-i", str(input_wav),
        "-c:a", "libmp3lame",
        "-q:a", "2",
        str(output_mp3),
    ]
    result = run(cmd)
    if result.returncode != 0:
        raise RuntimeError(f"MP3 encoding failed\n{result.stdout}")


def normalize_file(input_path: Path, output_path: Path, target_i: float, target_tp: float, target_lra: float, temp_wav: Path) -> None:
    """ファイルを正規化して出力"""
    output_ext = output_path.suffix.lower()

    # Step 1: 正規化してwavに出力
    normalize_to_wav(input_path, temp_wav, target_i, target_tp, target_lra)

    try:
        # Step 2: 目的の形式に変換
        if output_ext == ".ogg":
            wav_to_ogg(temp_wav, output_path)
        elif output_ext == ".mp3":
            wav_to_mp3(temp_wav, output_path)
        elif output_ext == ".wav":
            shutil.copy(str(temp_wav), str(output_path))
        else:
            raise RuntimeError(f"Unsupported output format: {output_ext}")
    finally:
        # Cleanup temp wav
        if temp_wav.exists():
            temp_wav.unlink()


def process_single_file(task: dict) -> dict:
    """単一ファイルを処理（並列処理用）"""
    path = task["path"]
    root = task["root"]
    backup_root = task["backup_root"]
    output_ext = task["output_ext"]
    output_suffix = task["output_suffix"]
    target_lufs = task["target_lufs"]
    target_tp = task["target_tp"]
    target_lra = task["target_lra"]
    index = task["index"]
    total = task["total"]

    # スレッドごとに固有のtemp wavファイル
    thread_id = threading.current_thread().ident
    temp_wav = SCRIPT_DIR / f"temp_normalize_{thread_id}.wav"

    rel_in = path.relative_to(root)
    backup_path = backup_root / rel_in
    backup_path.parent.mkdir(parents=True, exist_ok=True)

    output_path = path.with_name(f"{path.stem}{output_suffix}").with_suffix(output_ext)
    rel_out = output_path.relative_to(root)
    temp_out = output_path.with_name(f"{output_path.stem}.tmp{output_path.suffix}")

    result = {
        "path": path,
        "rel_in": rel_in,
        "rel_out": rel_out,
        "success": False,
        "size_kb": 0,
        "error": None,
    }

    try:
        shutil.move(str(path), str(backup_path))
        normalize_file(backup_path, temp_out, target_lufs, target_tp, target_lra, temp_wav)
        if output_path.exists():
            output_path.unlink()
        temp_out.replace(output_path)
        result["size_kb"] = output_path.stat().st_size / 1024
        result["success"] = True
        safe_print(f"[{index}/{total}] OK: {rel_in} -> {rel_out} ({target_lufs} LUFS, {result['size_kb']:.1f} KB)")
    except Exception as exc:
        result["error"] = str(exc)
        safe_print(f"[{index}/{total}] FAILED: {rel_in} ({exc})")
        if backup_path.exists():
            try:
                shutil.move(str(backup_path), str(path))
            except Exception:
                pass
        if temp_out.exists():
            try:
                temp_out.unlink()
            except Exception:
                pass
    finally:
        # Cleanup temp wav
        if temp_wav.exists():
            try:
                temp_wav.unlink()
            except Exception:
                pass

    return result


def main() -> int:
    parser = argparse.ArgumentParser(description="Normalize BGM/SE loudness with ffmpeg + oggenc2 (LUFS).")
    parser.add_argument("--input", default=DEFAULT_INPUT_DIR, help="Root folder to scan for audio files.")
    parser.add_argument("--backup", default=DEFAULT_BACKUP_DIR, help=f"Backup folder (default: {DEFAULT_BACKUP_DIR}).")
    parser.add_argument("--output-ext", default=DEFAULT_OUTPUT_EXT, help="Output extension (default .ogg).")
    parser.add_argument("--output-suffix", default=DEFAULT_OUTPUT_SUFFIX, help="Suffix for normalized files (default _norm).")
    parser.add_argument("--bgm", type=float, default=-10.0, help="Target LUFS for BGM (default -10).")
    parser.add_argument("--se", type=float, default=-10.0, help="Target LUFS for SE (default -10).")
    parser.add_argument("--default", type=float, default=-10.0, help="Target LUFS for others (default -10).")
    parser.add_argument("--tp", type=float, default=-1.0, help="True peak (default -1.0).")
    parser.add_argument("--lra", type=float, default=11.0, help="Loudness range (default 11).")
    parser.add_argument("--workers", "-j", type=int, default=DEFAULT_WORKERS, help=f"Number of parallel workers (default {DEFAULT_WORKERS}).")
    args = parser.parse_args()

    root = Path(args.input)
    if not root.exists():
        print(f"Input folder not found: {root}")
        return 1

    if not shutil.which("ffmpeg"):
        print("ffmpeg not found in PATH. Please install ffmpeg and retry.")
        return 1

    output_ext = normalize_output_ext(args.output_ext)

    # ogg出力の場合はoggenc2が必要
    if output_ext == ".ogg" and not OGGENC.exists():
        print(f"oggenc2.exe not found: {OGGENC}")
        print("Unity FMOD互換のoggを生成するにはoggenc2が必要です。")
        print("https://www.rarewares.org/ogg-oggenc.php からダウンロードしてください。")
        return 1

    output_suffix = normalize_output_suffix(args.output_suffix)

    timestamp = datetime.datetime.now().strftime("%Y%m%d_%H%M%S")
    backup_root = Path(args.backup) / f"_backup_{timestamp}"
    backup_root.mkdir(parents=True, exist_ok=True)

    files = [p for p in root.rglob("*") if p.suffix.lower() in SUPPORTED_EXTS]

    # 既に正規化済みのファイルを除外
    files = [p for p in files if not is_already_normalized(p, output_suffix)]

    if not files:
        print("No audio files found to process.")
        return 0

    print(f"処理対象: {len(files)} ファイル")
    print(f"並列数: {args.workers}")
    print()

    # タスクリストを作成
    tasks = []
    for i, path in enumerate(files, 1):
        target_lufs = detect_target_lufs(path, args.bgm, args.se, args.default)
        tasks.append({
            "path": path,
            "root": root,
            "backup_root": backup_root,
            "output_ext": output_ext,
            "output_suffix": output_suffix,
            "target_lufs": target_lufs,
            "target_tp": args.tp,
            "target_lra": args.lra,
            "index": i,
            "total": len(files),
        })

    # 並列処理
    success = 0
    failed = 0

    with ThreadPoolExecutor(max_workers=args.workers) as executor:
        futures = {executor.submit(process_single_file, task): task for task in tasks}
        for future in as_completed(futures):
            result = future.result()
            if result["success"]:
                success += 1
            else:
                failed += 1

    # Cleanup any remaining temp files
    for temp_file in SCRIPT_DIR.glob("temp_normalize_*.wav"):
        try:
            temp_file.unlink()
        except Exception:
            pass

    print()
    print(f"===== 完了 =====")
    print(f"成功: {success}")
    print(f"失敗: {failed}")
    print(f"Backup saved to: {backup_root}")
    return 0 if failed == 0 else 1


if __name__ == "__main__":
    sys.exit(main())
