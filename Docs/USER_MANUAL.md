# GemKB Harvester - User Manual

## Welcome to GemKB Harvester
GemKB Harvester is your powerful assistant for harvesting knowledge from transcriptions. This tool helps you organize, clean, and integrate text data into a structured JSON Knowledge Base.

---

## 1. Getting Started
When you open the application, you will see the main dashboard. 

### Initial Configuration
1.  Open `settings.json` in the application folder.
2.  Define your **Themes** (e.g., "English", "General").
3.  Set the `InputFolder` (where your raw TXT files are) and `OutputKbFolder` (where the JSON knowledge base will go).
4.  Restart the application or click **Refrescar**.

## 2. The Harvesting Process

### Step 1: Cleaning Transcriptions
1.  Select the desired theme from the dropdown menu.
2.  Select the files you want to process from the list.
3.  Click **Procesar Seleccionados**.
4.  The app will clean the text and move it to a `processed` folder inside your input directory.

### Step 2: Integrating to Knowledge Base
1.  Once cleaned, click **Integrar a KB**.
2.  The application will transform the text into structured JSON entries.
3.  You can enable **Auto-eliminar procesados** to keep your workspace clean after a successful integration.

## 3. Maintenance and Security

### Verify Health (🏥)
Use this tool to check if any file in your Knowledge Base has been modified externally or corrupted. The app compares the current file content with recorded "digital signatures" (hashes).

### Repair Integrity (🔧)
If you have manually edited JSON files and want to "approve" the changes, use the Repair tool. This will update the signatures to match the current state of the files.

### Panic Button (🚨)
In case of emergency or before a major update, click the Panic Button. It creates an instant backup of your entire Knowledge Base and clears temporary processing data.

## 4. Advanced Usage (CLI)
GemKB Harvester supports a headless mode for advanced users and automation.

To use the CLI:
1.  Open PowerShell or Command Prompt.
2.  Navigate to the application folder.
3.  Run the executable with the `--headless` flag followed by your desired commands.

**Available Commands:**
- `--backup`: Create a ZIP backup of all Data.
- `--health-check`: Scan all KBs for corruption.
- `--repair`: Fix integrity issues by updating signatures.

*Example:* `.\GemKBHarvester.exe --headless --backup --health-check`

## 5. UI Customization
The app supports Dark Mode and Toast Notifications. These can be toggled in the `settings.json` file under the `Ui` section.

---

**Version 1.1**
*Created by Jenny Henselane*
