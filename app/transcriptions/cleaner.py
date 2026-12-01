import re
import hashlib
import json

class TranscriptCleaner:
    @staticmethod
    def clean_transcription_text(text: str) -> dict:
        original_length = len(text)
        # 1) Extract timestamps like [00:12:34] and remove them
        timestamps = re.findall(r"\[\d{1,2}:\d{2}:\d{2}\]", text)
        timestamp_count = len(timestamps)
        cleaned = re.sub(r"\[\d{1,2}:\d{2}:\d{2}\]", "", text)
        # 2) Remove common ads/marketing tokens conservatively
        cleaned = re.sub(r"(?i)\b(Suscríbete|Suscribete|Subscribe|Like|Ad|Advert|Publicidad|Anuncio|Promo)\b", "", cleaned)
        # 3) Generic noise cleanup: extra spaces
        cleaned = re.sub(r"\s+", " ", cleaned).strip()

        cleaned_length = len(cleaned)
        # Simple metrics
        md5_checksum = hashlib.md5(cleaned.encode('utf-8')).hexdigest()
        removed = {
            "timestamps": timestamp_count,
            "ads": 0,
            "noise": 0
        }
        removed["ads"] = max(0, sum(1 for _ in re.finditer(r"(?i)\b(Suscríbete|Suscribete|Subscribe|Like|Ad|Advert|Publicidad|Anuncio|Promo)\b", text)))
        # Quality score: ratio cleaned/original
        quality_score = max(0.0, min(1.0, cleaned_length / max(original_length, 1)))
        has_timestamps = timestamp_count > 0
        timestamps_format = "HH:MM:SS" if has_timestamps else "ND"

        return {
            "cleaned_text": cleaned,
            "original_length": original_length,
            "cleaned_length": cleaned_length,
            "has_timestamps": has_timestamps,
            "timestamps_format": timestamps_format,
            "quality_score": quality_score,
            "md5_checksum": md5_checksum,
            "removed_elements": removed,
        }

    @staticmethod
    def clean_transcription_file(file_path: str) -> dict:
        with open(file_path, 'r', encoding='utf-8') as f:
            text = f.read()
        return TranscriptCleaner.clean_transcription_text(text)
