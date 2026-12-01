import json
import time
from typing import List, Dict

class ModuleGenerationService:
    def __init__(self, mode: str = "LITE", language: str = "es"):
        self.mode = mode
        self.language = language

    def generate_modules(self, cleaned_text: str, config: dict | None = None) -> dict:
        # Simple heuristic: split into n modules based on word count
        words = cleaned_text.split()
        word_count = len(words)
        mode = self.mode or "LITE"
        # Thresholds
        if mode == "FULL" or word_count > 1500:
            n = min(5, max(2, int(word_count / 400) + 1))
        else:
            n = 1
        modules: List[Dict] = []
        if n == 1:
            mod = {
                "module_index": 1,
                "title": "Módulo 1",
                "start_time": None,
                "end_time": None,
                "prerequisites": [],
                "objectives": ["Objetivo general del módulo"],
                "content": cleaned_text,
                "metadata": json.dumps({
                    "ModuleIndex": 1,
                    "Title": "Módulo 1",
                    "StartTime": None,
                    "EndTime": None,
                    "Prerequisites": [],
                    "Objectives": ["Objetivo general"],
                    "Keywords": [],
                    "WordCount": word_count,
                    "QualityScore": 0.95,
                    "Language": self.language,
                    "GenerationMode": mode,
                })
            }
            modules.append(mod)
        else:
            chunk_size = max(100, int(len(words) / n))
            for i in range(n):
                start = i * chunk_size
                end = min((i + 1) * chunk_size, len(words))
                part = " ".join(words[start:end])
                mod = {
                    "module_index": i + 1,
                    "title": f"Módulo {i+1}",
                    "start_time": None,
                    "end_time": None,
                    "prerequisites": [f"Módulo {j+1}" for j in range(i)],
                    "objectives": [f"Objetivo del módulo {i+1}"],
                    "content": part,
                    "metadata": json.dumps({
                        "ModuleIndex": i + 1,
                        "Title": f"Módulo {i+1}",
                        "StartTime": None,
                        "EndTime": None,
                        "Prerequisites": [f"Módulo {j+1}" for j in range(i)],
                        "Objectives": [f"Objetivo del módulo {i+1}"],
                        "Keywords": [],
                        "WordCount": len(part.split()),
                        "QualityScore": 0.95,
                        "Language": self.language,
                        "GenerationMode": mode,
                    })
                }
                modules.append(mod)

        return {
            "modules": modules,
            "used_ai": False,
            "processing_time": 0.0,
            "error_message": None
        }
