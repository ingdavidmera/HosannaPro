[CmdletBinding()]
param(
    [Parameter(Mandatory)]
    [string] $Package
)

$ErrorActionPreference = 'Stop'
$Package = (Resolve-Path -LiteralPath $Package).Path
$resources = @(
    @{
        Default = '[DialogBitmap]'
        File = 'HosannaPro-Asistente.bmp'
        Key = 'HosannaProAsistente.bmp'
        Dialogs = @('WelcomeDlg', 'ExitDialog')
    }
    @{
        Default = '[BannerBitmap]'
        File = 'HosannaPro-Banner.bmp'
        Key = 'HosannaProBanner.bmp'
        Dialogs = @('FolderDlg', 'VerifyReadyDlg', 'ProgressDlg')
    }
)

function Invoke-MsiView([string] $Query, $Value, [switch] $ReadDialogs) {
    $view = $database.OpenView($Query)
    try {
        if ($null -eq $Value) {
            $view.Execute()
        } else {
            $view.Execute($Value)
        }

        if ($ReadDialogs) {
            while ($row = $view.Fetch()) {
                try {
                    $row.GetType().InvokeMember('StringData', 'GetProperty', $null, $row, @(1))
                } finally {
                    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($row)
                }
            }
        }
    } finally {
        $view.Close()
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($view)
    }
}

$installer = New-Object -ComObject WindowsInstaller.Installer
try {
    # Mode 1 opens the MSI as a transaction. Publish it only after Commit.
    $database = $installer.OpenDatabase($Package, 1)
    try {
        foreach ($resource in $resources) {
            $image = Join-Path $PSScriptRoot ('Imagenes\' + $resource.File)
            # The classic theme uses 1048577 (visible and fixed size).
            $controls = "Type='Bitmap' AND Text='$($resource.Default)' AND Attributes=1048577"
            $dialogs = @(Invoke-MsiView "SELECT Dialog_ FROM Control WHERE $controls" -ReadDialogs)
            foreach ($dialog in $resource.Dialogs) {
                if ($dialogs -notcontains $dialog) {
                    throw "Falta el control de imagen de $dialog en el asistente MSI."
                }
            }

            $record = $installer.CreateRecord(1)
            try {
                $record.SetStream(1, $image)
                Invoke-MsiView "INSERT INTO Binary (Name, Data) VALUES ('$($resource.Key)', ?)" $record
            } finally {
                [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($record)
            }

            # Leave the controls visible and let Windows Installer scale the bitmaps.
            Invoke-MsiView "UPDATE Control SET Text='$($resource.Key)', Attributes=1 WHERE $controls"
        }
        $database.Commit()
    } finally {
        [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($database)
    }
} finally {
    [void][Runtime.InteropServices.Marshal]::FinalReleaseComObject($installer)
}
