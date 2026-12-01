<# =====================================================
# Excel Template Generator Script
# Generates professional Excel templates for FinanzPersonal
# Usage: .\Generate-ExcelTemplates.ps1
# ===================================================== #>

param(
    [string]$OutputDirectory = "..\Resources\ExcelTemplates",
    [switch]$Force
)

$ErrorActionPreference = "Stop"

Write-Host "====================================================" -ForegroundColor Cyan
Write-Host "  Excel Template Generator - FinanzPersonal" -ForegroundColor Cyan
Write-Host "====================================================" -ForegroundColor Cyan
Write-Host ""

# Verify EPPlus is available
try {
    $epplusPackage = Get-Package -Name EPPlus -ErrorAction SilentlyContinue
    if (-not $epplusPackage) {
        Write-Host "Installing EPPlus..." -ForegroundColor Yellow
        Install-Package EPPlus -Source NuGet -Force -Confirm:$false | Out-Null
    }
} catch {
    Write-Host "Warning: Could not verify EPPlus. Using alternative method." -ForegroundColor Yellow
}

# Create output directory
$outputPath = Join-Path (Get-Location) $OutputDirectory
if (-not (Test-Path $outputPath)) {
    New-Item -ItemType Directory -Path $outputPath -Force | Out-Null
    Write-Host "Created directory: $outputPath" -ForegroundColor Green
}

# Color scheme (Fluent Design inspired)
$colors = @{
    Primary = "#6366f1"      # Indigo
    Secondary = "#8b8ea8"    # Gray
    Background = "#0f1219"   # Dark background
    Surface = "#1a1d2e"      # Surface color
    Success = "#10b981"      # Green
    Warning = "#f59e0b"      # Amber
    Error = "#ef4444"        # Red
    White = "#ffffff"
    TextPrimary = "#ffffff"
    TextSecondary = "#8b8ea8"
    Border = "#2a2d3e"
}

function New-ExcelPackage {
    param([string]$FileName)
    
    # Create a basic XML spreadsheet for compatibility
    $xml = '<?xml version="1.0" encoding="UTF-8"?>
<?mso-application progid="Excel.Sheet"?>
<Workbook xmlns="urn:schemas-microsoft-com:office:spreadsheet"
          xmlns:ss="urn:schemas-microsoft-com:office:spreadsheet">
  <DocumentProperties xmlns="urn:schemas-microsoft-com:office:office">
    <Title>FinanzPersonal Template</Title>
    <Author>GemKB Harvester</Author>
    <Created>' + (Get-Date -Format "yyyy-mm-ddTHH:mm:ssZ") + '</Created>
  </DocumentProperties>
  <Styles>
    <Style ss:ID="Default">
      <Alignment ss:Vertical="Center"/>
    </Style>
    <Style ss:ID="Header">
      <Font ss:Bold="1" ss:Size="12" ss:Color="#FFFFFF"/>
      <Interior ss:Color="#6366f1" ss:Pattern="Solid"/>
      <Alignment ss:Horizontal="Center" ss:Vertical="Center"/>
      <Borders>
        <Border ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#2a2d3e"/>
      </Borders>
    </Style>
    <Style ss:ID="Title">
      <Font ss:Bold="1" ss:Size="18" ss:Color="#1a1d2e"/>
      <Alignment ss:Horizontal="Center" ss:Vertical="Center"/>
    </Style>
    <Style ss:ID="Subtitle">
      <Font ss:Size="11" ss:Color="#8b8ea8"/>
      <Alignment ss:Horizontal="Center" ss:Vertical="Center"/>
    </Style>
    <Style ss:ID="Currency">
      <NumberFormat ss:Format="$#,##0.00"/>
      <Alignment ss:Horizontal="Right"/>
    </Style>
    <Style ss:ID="Date">
      <NumberFormat ss:Format="yyyy-mm-dd"/>
    </Style>
    <Style ss:ID="Income">
      <Font ss:Color="#10b981"/>
      <NumberFormat ss:Format="$#,##0.00"/>
    </Style>
    <Style ss:ID="Expense">
      <Font ss:Color="#ef4444"/>
      <NumberFormat ss:Format="$#,##0.00"/>
    </Style>
    <Style ss:ID="Percent">
      <NumberFormat ss:Format="0.0%"/>
    </Style>
    <Style ss:ID="TotalRow">
      <Font ss:Bold="1" ss:Size="12"/>
      <Interior ss:Color="#f3f4f6" ss:Pattern="Solid"/>
    </Style>
    <Style ss:ID="CategoryRow">
      <Interior ss:Color="#e5e7eb" ss:Pattern="Solid"/>
    </Style>
    <Style ss:ID="Border">
      <Borders>
        <Border ss:LineStyle="Continuous" ss:Weight="1" ss:Color="#2a2d3e"/>
      </Borders>
    </Style>
  </Styles>
'
    return $xml
}

function Add-Worksheet {
    param(
        [string]$Name,
        [string]$Content
    )
    
    return @"
  <Worksheet ss:Name="$Name">
    <Table>
      $Content
    </Table>
  </Worksheet>
"@
}

function Add-Row {
    param(
        [string[]]$Cells,
        [string]$Style = "Default"
    )
    
    $cellXml = ""
    foreach ($cell in $Cells) {
        $cellType = "String"
        if ($cell -match '^-?[\d,]+\.?\d*$' -and $cell -notmatch '[a-zA-Z]') {
            $cellType = "Number"
        }
        $cellXml += "      <Cell ss:StyleID=""$Style""><Data ss:Type=""$cellType"">$cell</Data></Cell>"
    }
    
    return @"
      <Row>
        $cellXml
      </Row>
"@
}

# =====================================================
# Generate Transaction Template
# =====================================================
Write-Host "Generating TransactionTemplate.xml..." -ForegroundColor Yellow

$xml = New-ExcelPackage

# Transaction sheet
$transactionContent = @"
          <Column ss:Width="100"/>
          <Column ss:Width="250"/>
          <Column ss:Width="120"/>
          <Column ss:Width="120"/>
          <Column ss:Width="80"/>
          <Column ss:Width="300"/>
          
          <Row ss:Height="35">
            <Cell ss:MergeAcross="5" ss:StyleID="Title">
              <Data ss:Type="String">Plantilla de Transacciones Financieras</Data>
            </Cell>
          </Row>
          <Row ss:Height="20">
            <Cell ss:MergeAcross="5" ss:StyleID="Subtitle">
              <Data ss:Type="String">GemKB Harvester / FinanzPersonal</Data>
            </Cell>
          </Row>
          <Row ss:Height="15"/>
          
          <Row ss:StyleID="Header">
            <Cell><Data ss:Type="String">Fecha</Data></Cell>
            <Cell><Data ss:Type="String">Descripción</Data></Cell>
            <Cell><Data ss:Type="String">Categoría</Data></Cell>
            <Cell><Data ss:Type="String">Monto</Data></Cell>
            <Cell><Data ss:Type="String">Tipo</Data></Cell>
            <Cell><Data ss:Type="String">Notas</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Date"><Data ss:Type="String">2024-01-15</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Salario mensual</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Ingresos</Data></Cell>
            <Cell ss:StyleID="Income"><Data ss:Type="Number">5000.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Ingreso</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Salary January 2024</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Date"><Data ss:Type="String">2024-01-16</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Supermercado</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Alimentación</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="Number">150.50</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Weekly groceries</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Date"><Data ss:Type="String">2024-01-17</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Netflix</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Entretenimiento</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="Number">15.99</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Monthly subscription</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Date"><Data ss:Type="String">2024-01-18</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gasolina</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Transporte</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="Number">45.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Full tank</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Date"><Data ss:Type="String">2024-01-19</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Electricidad</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Servicios</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="Number">85.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Monthly electricity bill</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Date"><Data ss:Type="String">2024-01-20</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Freelance Project</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Ingresos</Data></Cell>
            <Cell ss:StyleID="Income"><Data ss:Type="Number">1200.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Ingreso</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Web development project</Data></Cell>
          </Row>
          
          <Row ss:Height="20"/>
          <Row ss:StyleID="TotalRow">
            <Cell ss:MergeAcross="2"><Data ss:Type="String">Totales:</Data></Cell>
            <Cell ss:Index="4"/>
            <Cell ss:Index="5"/>
            <Cell ss:Index="6"/>
          </Row>
"@

$xml += Add-Worksheet -Name "Transacciones" -Content $transactionContent

# Instructions sheet
$instructionsContent = @"
          <Column ss:Width="150"/>
          <Column ss:Width="500"/>
          
          <Row ss:Height="35">
            <Cell ss:MergeAcross="1" ss:StyleID="Title">
              <Data ss:Type="String">Instrucciones de Uso</Data>
            </Cell>
          </Row>
          <Row ss:Height="20"/>
          
          <Row ss:StyleID="Header">
            <Cell><Data ss:Type="String">Campo</Data></Cell>
            <Cell><Data ss:Type="String">Descripción</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Fecha</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Fecha de la transacción en formato AAAA-MM-DD (ej: 2024-01-15)</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Descripción</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Concepto o nombre de la transacción</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Categoría</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Clasificación: Ingresos, Alimentación, Transporte, Servicios, Entretenimiento, Salud, Educación, Otros</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Monto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Cantidad en números decimales. Use punto como separador decimal (ej: 150.50)</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Tipo</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Escriba "Ingreso" para entradas de dinero, "Gasto" para salidas</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Notas</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Información adicional opcional sobre la transacción</Data></Cell>
          </Row>
          
          <Row ss:Height="25"/>
          <Row>
            <Cell ss:MergeAcross="1" ss:StyleID="Subtitle">
              <Data ss:Type="String">Esta plantilla se puede importar directamente en FinanzPersonal desde el módulo de Importación de Transacciones.</Data>
            </Cell>
          </Row>
"@

$xml += Add-Worksheet -Name "Instrucciones" -Content $instructionsContent

# Categories sheet
$categoriesContent = @"
          <Column ss:Width="200"/>
          <Column ss:Width="150"/>
          <Column ss:Width="350"/>
          
          <Row ss:Height="35">
            <Cell ss:MergeAcross="2" ss:StyleID="Title">
              <Data ss:Type="String">Categorías Predefinidas</Data>
            </Cell>
          </Row>
          <Row ss:Height="20"/>
          
          <Row ss:StyleID="Header">
            <Cell><Data ss:Type="String">Categoría</Data></Cell>
            <Cell><Data ss:Type="String">Tipo</Data></Cell>
            <Cell><Data ss:Type="String">Ejemplos</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Ingresos</Data></Cell>
            <Cell ss:StyleID="Income"><Data ss:Type="String">Ingreso</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Salario, Bonos, Inversiones, Freelance, Dividendos, Alquiler</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Alimentación</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Supermercado, Restaurantes, Cafeterías, Comida para llevar</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Transporte</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gasolina, Taxi, Metro, Bus, Uber, Mantenimiento vehicular</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Servicios</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Electricidad, Agua, Internet, Teléfono, Gas, Cable</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Entretenimiento</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Cine, Streaming (Netflix, Spotify), Videojuegos, Eventos, Conciertos</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Salud</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Farmacia, Médico, Dentista, Gimnasio, Seguro médico</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Educación</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Cursos, Libros, Materiales escolares, Capacitación</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Vivienda</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Alquiler, Hipoteca, Mantenimiento, Seguros</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Otros</Data></Cell>
            <Cell ss:StyleID="Expense"><Data ss:Type="String">Gasto</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gastos varios no categorizados</Data></Cell>
          </Row>
"@

$xml += Add-Worksheet -Name "Categorías" -Content $categoriesContent

$xml += "</Workbook>"

# Save file
$xml | Out-File -Encoding UTF8 -FilePath (Join-Path $outputPath "TransactionTemplate.xml")
Write-Host "  Created: TransactionTemplate.xml" -ForegroundColor Green

# =====================================================
# Generate Portfolio Template
# =====================================================
Write-Host "Generating PortfolioTemplate.xml..." -ForegroundColor Yellow

$xml = New-ExcelPackage

$portfolioContent = @"
          <Column ss:Width="180"/>
          <Column ss:Width="100"/>
          <Column ss:Width="100"/>
          <Column ss:Width="120"/>
          <Column ss:Width="120"/>
          <Column ss:Width="120"/>
          <Column ss:Width="120"/>
          <Column ss:Width="120"/>
          <Column ss:Width="120"/>
          
          <Row ss:Height="35">
            <Cell ss:MergeAcross="8" ss:StyleID="Title">
              <Data ss:Type="String">Cartera de Inversiones</Data>
            </Cell>
          </Row>
          <Row ss:Height="20">
            <Cell ss:MergeAcross="8" ss:StyleID="Subtitle">
              <Data ss:Type="String">GemKB Harvester / FinanzPersonal - Asset Allocation</Data>
            </Cell>
          </Row>
          <Row ss:Height="15"/>
          
          <Row ss:StyleID="Header">
            <Cell><Data ss:Type="String">Nombre</Data></Cell>
            <Cell><Data ss:Type="String">Símbolo</Data></Cell>
            <Cell><Data ss:Type="String">Tipo</Data></Cell>
            <Cell><Data ss:Type="String">Categoría</Data></Cell>
            <Cell><Data ss:Type="String">Asignación %</Data></Cell>
            <Cell><Data ss:Type="String">Valor Actual</Data></Cell>
            <Cell><Data ss:Type="String">Costo Base</Data></Cell>
            <Cell><Data ss:Type="String">Cantidad</Data></Cell>
            <Cell><Data ss:Type="String">Es Principal</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Vanguard S&P 500 ETF</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">VOO</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">ETF</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Renta Variable</Data></Cell>
            <Cell ss:StyleID="Percent"><Data ss:Type="Number">0.40</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">40000.00</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">35000.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="Number">85</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Sí</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Vanguard Total Bond ETF</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">BND</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">ETF</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Renta Fija</Data></Cell>
            <Cell ss:StyleID="Percent"><Data ss:Type="Number">0.30</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">30000.00</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">31000.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="Number">400</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Sí</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Apple Inc.</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">AAPL</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Acción</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Renta Variable</Data></Cell>
            <Cell ss:StyleID="Percent"><Data ss:Type="Number">0.10</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">10000.00</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">8500.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="Number">50</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">No</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Microsoft Corp.</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">MSFT</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Acción</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Renta Variable</Data></Cell>
            <Cell ss:StyleID="Percent"><Data ss:Type="Number">0.10</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">10000.00</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">9000.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="Number">25</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">No</Data></Cell>
          </Row>
          
          <Row ss:StyleID="Border">
            <Cell ss:StyleID="Default"><Data ss:Type="String">Gold Trust</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">IAU</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">ETF</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">Materias Primas</Data></Cell>
            <Cell ss:StyleID="Percent"><Data ss:Type="Number">0.10</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">10000.00</Data></Cell>
            <Cell ss:StyleID="Currency"><Data ss:Type="Number">9500.00</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="Number">300</Data></Cell>
            <Cell ss:StyleID="Default"><Data ss:Type="String">No</Data></Cell>
          </Row>
"@

$xml += Add-Worksheet -Name "Cartera" -Content $portfolioContent

$xml += "</Workbook>"
$xml | Out-File -Encoding UTF8 -FilePath (Join-Path $outputPath "PortfolioTemplate.xml")
Write-Host "  Created: PortfolioTemplate.xml" -ForegroundColor Green

# =====================================================
# Summary
# =====================================================
Write-Host ""
Write-Host "====================================================" -ForegroundColor Cyan
Write-Host "  Templates generated successfully!" -ForegroundColor Green
Write-Host "====================================================" -ForegroundColor Cyan
Write-Host ""
Write-Host "Output directory: $outputPath" -ForegroundColor White
Write-Host ""
Write-Host "Templates created:" -ForegroundColor Yellow
Write-Host "  1. TransactionTemplate.xml - For importing financial transactions" -ForegroundColor White
Write-Host "  2. PortfolioTemplate.xml - For asset allocation tracking" -ForegroundColor White
Write-Host ""
Write-Host "Usage:" -ForegroundColor Yellow
Write-Host "  - Open templates in Microsoft Excel or compatible spreadsheet" -ForegroundColor White
Write-Host "  - Fill in your data following the column headers" -ForegroundColor White
Write-Host "  - Import in FinanzPersonal via File > Import > Transactions" -ForegroundColor White
Write-Host ""
