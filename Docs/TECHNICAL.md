# GemKB Harvester - Technical Documentation

## 1. Overview
GemKB Harvester is a desktop application designed to streamline the process of transforming raw transcription text files into structured Knowledge Base (KB) entries in JSON format. It includes features for data cleaning, integrity verification, and enterprise-grade backup.

## 2. Architecture
The application is built using **WPF (Windows Presentation Foundation)** on **.NET Core**. It follows a service-oriented architectural pattern to separate concerns between the UI, data models, and processing logic.

### 2.1 Technology Stack
- **Language:** C#
- **Framework:** .NET 6.0+
- **UI:** XAML (WPF)
- **Serialization:** System.Text.Json
- **Hashing:** SHA256 (System.Security.Cryptography)

## 3. Core Components

### 3.1 Services
- **`SettingsService`**: Manages the persistence of `settings.json`. It provides methods to load and save application configurations, including theme paths and UI preferences.
- **`TranscriptionProcessor`**: Contains the core logic for text normalization. It removes unwanted artifacts from transcriptions and maps cleaned text to the `KbEntry` model.
- **`JsonExporter`**: Handles the serialization of KB entries to the filesystem. It also maintains a `manifest.json` (or configured checksum file) to track file integrity.
- **`IntegrityService`**: Scans the output directories, calculates SHA256 hashes of JSON files, and compares them against the manifest to detect corruption or unauthorized modifications.
- **`BackupService`**: Provides functionality for creating ZIP-compressed backups of all Knowledge Bases and configuration files. Supports "Panic" operations that secure the workspace.
- **`ToastNotificationService`**: Provides visual feedback through Windows system notifications for long-running processes.

### 3.2 Data Models
- **`AppSettings`**: Hierarchical configuration including General Settings (Backups, Checksums), Theme Settings (Folders, Blacklists), and UI Settings (Dark Mode, Notifications).
- **`KbEntry`**: Represents a single unit of knowledge. Fields include `Title`, `Content`, `Category`, `Source`, `Timestamp`, and `Metadata`.

## 4. Headless Mode (CLI)
The application can be executed in headless mode for automated workflows or server environments.

### 4.1 CLI Arguments
- `--headless`: Required to enable CLI mode.
- `--backup`: Triggers an immediate full backup of all configured KBs.
- `--health-check`: Performs an integrity audit across all themes and prints a summary to the console.
- `--repair`: Automatically updates checksums for all KB entries to match current file contents.

Example usage:
```powershell
.\GemKBHarvester.exe --headless --health-check --backup
```

## 5. Data Workflow

1.  **Ingestion**: The app scans the `InputFolder` defined in the selected theme for `.txt` files.
2.  **Cleaning**: The user selects files to process. `TranscriptionProcessor` cleans the text and saves intermediate files to a `processed/` subfolder.
3.  **Integration**: Cleaned files are parsed into `KbEntry` objects and saved as `.json` files in the `OutputKbFolder`.
4.  **Manifest Update**: Every time a new JSON is saved, the `JsonExporter` updates the `checksums.json` with the file's hash.

## 6. Security & Integrity
- **Checksum Manifest**: Each KB entry has a corresponding SHA256 hash stored in a manifest. The "Verify Health" tool uses this to ensure total data integrity.
- **Panic Button**: A quick-action mechanism that triggers an immediate backup of the entire KB directory and clears sensitive temporary/processed data.

## 6. Configuration (`settings.json`)
The application relies on a `settings.json` file in the root directory.
Example structure:
```json
{
  "General": {
    "BackupEnabled": true,
    "ChecksumsFile": "checksums.json"
  },
  "Themes": {
    "ingles": {
      "InputFolder": "C:\\KB\\Input\\En",
      "OutputKbFolder": "C:\\KB\\Output\\En"
    }
  },
  "Ui": {
    "DarkMode": true
  }
}
```
