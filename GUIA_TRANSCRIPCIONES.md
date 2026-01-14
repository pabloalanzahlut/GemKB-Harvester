# 📚 Guía Completa: Gestión de Transcripciones para Finanzas Personal

## 🎯 Objetivo
Crear una base de conocimiento local a partir de videos de YouTube sobre **Finanzas Personales**, **Inversiones** y **Negocios Digitales** para que tu Asesor Financiero Local pueda responder preguntas sin conexión a internet.

---

## 📋 Requisitos Previos
1. ✅ Python 3.8 o superior instalado
2. ✅ `yt-dlp` instalado (`pip install yt-dlp`)
3. ✅ `whisper` de OpenAI instalado (`pip install openai-whisper`)
4. ✅ FFmpeg instalado y en PATH del sistema

---

## 🔧 PASO 1: Preparar el Entorno

### 1.1 Crear Carpetas de Trabajo
```powershell
# Desde la raíz de tu proyecto
cd "C:\Users\Alan\source\repos\GemKB Harvester"

# Crear estructura de carpetas
mkdir youtube_raw
mkdir youtube_transcripts
mkdir knowledge\negocios
mkdir knowledge\inversiones
mkdir knowledge\finanzas
```

### 1.2 Verificar Instalaciones
```powershell
# Verificar yt-dlp
yt-dlp --version

# Verificar whisper
python -c "import whisper; print(whisper.__version__)"

# Verificar FFmpeg
ffmpeg -version
```

---

## 📥 PASO 2: Descargar Audio de YouTube

### 2.1 Descargar un Video Individual
```powershell
# Ejemplo: Video sobre inversión en dividendos
yt-dlp -x --audio-format mp3 --audio-quality 0 `
  -o "youtube_raw/%(title)s.%(ext)s" `
  "https://www.youtube.com/watch?v=VIDEO_ID"
```

### 2.2 Descargar una Lista de Reproducción Completa
```powershell
# Ejemplo: Playlist de finanzas personales
yt-dlp -x --audio-format mp3 --audio-quality 0 `
  -o "youtube_raw/%(playlist_index)s-%(title)s.%(ext)s" `
  "https://www.youtube.com/playlist?list=PLAYLIST_ID"
```

### 2.3 Descargar Todos los Videos de un Canal (Últimos 50)
```powershell
# Ejemplo: Canal de negocios digitales
yt-dlp -x --audio-format mp3 --audio-quality 0 `
  --playlist-end 50 `
  -o "youtube_raw/%(uploader)s-%(title)s.%(ext)s" `
  "https://www.youtube.com/@NOMBRE_CANAL/videos"
```

---

## 🎙️ PASO 3: Transcribir Audio con Whisper

### 3.1 Script de Transcripción Automática
Crea un archivo `transcribe_batch.py`:

```python
import whisper
import os
import json
from pathlib import Path

# Configuración
INPUT_FOLDER = "youtube_raw"
OUTPUT_FOLDER = "youtube_transcripts"
MODEL_SIZE = "base"  # tiny, base, small, medium, large

# Cargar modelo Whisper
print(f"Cargando modelo Whisper '{MODEL_SIZE}'...")
model = whisper.load_model(MODEL_SIZE)

# Procesar todos los archivos MP3
for audio_file in Path(INPUT_FOLDER).glob("*.mp3"):
    print(f"\n🎙️ Transcribiendo: {audio_file.name}")
    
    # Transcribir
    result = model.transcribe(str(audio_file), language="es")
    
    # Guardar transcripción
    output_file = Path(OUTPUT_FOLDER) / f"{audio_file.stem}.txt"
    with open(output_file, "w", encoding="utf-8") as f:
        f.write(result["text"])
    
    print(f"✅ Guardado en: {output_file}")

print("\n🎉 ¡Transcripción completada!")
```

### 3.2 Ejecutar Transcripción
```powershell
python transcribe_batch.py
```

---

## 🗂️ PASO 4: Convertir a Formato JSON para Finanzas Personal

### 4.1 Script de Conversión a JSON
Crea un archivo `convert_to_kb.py`:

```python
import json
import hashlib
from pathlib import Path
from datetime import datetime

# Configuración
TRANSCRIPTS_FOLDER = "youtube_transcripts"
CATEGORIES = {
    "finanzas": ["ahorro", "presupuesto", "deuda", "crédito"],
    "inversiones": ["bolsa", "dividendos", "ETF", "acciones", "bonos"],
    "negocios": ["emprendimiento", "marketing", "ventas", "digital"]
}

def categorize_text(text):
    """Detecta la categoría basándose en palabras clave"""
    text_lower = text.lower()
    scores = {cat: sum(1 for kw in keywords if kw in text_lower) 
              for cat, keywords in CATEGORIES.items()}
    return max(scores, key=scores.get) if max(scores.values()) > 0 else "finanzas"

def create_kb_entry(file_path):
    """Crea una entrada de base de conocimiento"""
    with open(file_path, "r", encoding="utf-8") as f:
        content = f.read()
    
    # Dividir en fragmentos de ~500 palabras
    words = content.split()
    chunk_size = 500
    chunks = [" ".join(words[i:i+chunk_size]) for i in range(0, len(words), chunk_size)]
    
    entries = []
    for idx, chunk in enumerate(chunks):
        entry = {
            "KbId": hashlib.md5(f"{file_path.stem}_{idx}".encode()).hexdigest()[:8],
            "Domain": categorize_text(chunk),
            "Content": chunk,
            "CreatedAt": datetime.utcnow().isoformat()
        }
        entries.append(entry)
    
    return entries

# Procesar todas las transcripciones
all_entries = {"finanzas": [], "inversiones": [], "negocios": []}

for transcript_file in Path(TRANSCRIPTS_FOLDER).glob("*.txt"):
    print(f"📄 Procesando: {transcript_file.name}")
    entries = create_kb_entry(transcript_file)
    
    for entry in entries:
        all_entries[entry["Domain"]].append(entry)

# Guardar en archivos JSON por categoría
for category, entries in all_entries.items():
    if entries:
        output_file = Path(f"knowledge/{category}/kb_{category}.json")
        with open(output_file, "w", encoding="utf-8") as f:
            json.dump(entries, f, ensure_ascii=False, indent=2)
        print(f"✅ {len(entries)} entradas guardadas en: {output_file}")

print("\n🎉 ¡Conversión completada!")
```

### 4.2 Ejecutar Conversión
```powershell
python convert_to_kb.py
```

---

## ✅ PASO 5: Verificar la Base de Conocimiento

### 5.1 Ejecutar Script de Validación
```powershell
.\Validate-Finanzas.ps1
```

Deberías ver:
```
[OK] Carpeta 'knowledge/finanzas' detectada.
[OK] Carpeta 'knowledge/inversiones' detectada.
[OK] Carpeta 'knowledge/negocios' detectada.
```

### 5.2 Verificar Contenido de JSON
```powershell
# Ver cuántas entradas hay en cada categoría
(Get-Content knowledge\finanzas\kb_finanzas.json | ConvertFrom-Json).Count
(Get-Content knowledge\inversiones\kb_inversiones.json | ConvertFrom-Json).Count
(Get-Content knowledge\negocios\kb_negocios.json | ConvertFrom-Json).Count
```

---

## 🚀 PASO 6: Usar el Asesor Local

1. **Ejecutar la aplicación**:
   ```powershell
   bin\Debug\net9.0-windows10.0.19041.0\win-x64\FinanzasPersonal.exe
   ```

2. **Ir a la pestaña "🧠 Asesor Local"**

3. **Seleccionar el Dominio** (Finanzas, Inversiones o Negocios)

4. **Hacer una pregunta**, por ejemplo:
   - "¿Cuál es la mejor estrategia para invertir en dividendos?"
   - "¿Cómo puedo reducir mis gastos mensuales?"
   - "¿Qué es un embudo de ventas digital?"

5. El sistema buscará en tu base de conocimiento local y responderá **sin necesidad de internet**.

---

## 🔄 PASO 7: Actualizar la Base de Conocimiento

### 7.1 Agregar Nuevos Videos
```powershell
# Descargar nuevos videos
yt-dlp -x --audio-format mp3 -o "youtube_raw/%(title)s.%(ext)s" "URL_NUEVO_VIDEO"

# Transcribir
python transcribe_batch.py

# Convertir a JSON (se agregará a los archivos existentes)
python convert_to_kb.py
```

### 7.2 Reiniciar la Aplicación
La aplicación recargará automáticamente las bases de conocimiento al hacer la primera consulta.

---

## 📊 Ejemplo Completo de Workflow

```powershell
# 1. Descargar playlist de inversiones
yt-dlp -x --audio-format mp3 `
  -o "youtube_raw/%(title)s.%(ext)s" `
  "https://www.youtube.com/playlist?list=PLxxxxxx"

# 2. Transcribir
python transcribe_batch.py

# 3. Convertir a JSON
python convert_to_kb.py

# 4. Validar
.\Validate-Finanzas.ps1

# 5. Ejecutar aplicación
bin\Debug\net9.0-windows10.0.19041.0\win-x64\FinanzasPersonal.exe
```

---

## 🛠️ Solución de Problemas

### Problema: "yt-dlp no se reconoce"
**Solución**: Instalar con `pip install yt-dlp` y reiniciar terminal.

### Problema: "Whisper tarda mucho"
**Solución**: Usar modelo más pequeño (`tiny` o `base`) en lugar de `large`.

### Problema: "No encuentra FFmpeg"
**Solución**: Descargar desde https://ffmpeg.org/ y agregar a PATH.

### Problema: "El asesor dice 'No tengo conocimiento'"
**Solución**: Verificar que los archivos JSON existan en `knowledge/` y contengan datos.

---

## 📝 Notas Importantes

- **Privacidad**: Todo el proceso es 100% local. Tus transcripciones nunca salen de tu PC.
- **Rendimiento**: El modelo `base` de Whisper es un buen balance entre velocidad y precisión.
- **Almacenamiento**: Cada hora de video genera ~10-15 MB de transcripciones.
- **Legalidad**: Solo descarga contenido del que tengas permiso o que sea de uso educativo personal.

---

## 🎓 Recursos Recomendados

- **Canales de Finanzas**: Busca canales educativos en español sobre finanzas personales
- **Listas de Reproducción**: Crea tus propias listas temáticas en YouTube
- **Actualización**: Descarga nuevos videos mensualmente para mantener tu base actualizada

---

**¡Listo! Ahora tienes un asesor financiero personal que aprende de tus videos favoritos de YouTube.**
