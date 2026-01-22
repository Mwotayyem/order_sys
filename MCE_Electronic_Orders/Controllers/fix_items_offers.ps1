
try {
    $path = 'c:\Users\9901030597\source\repos\MCE_Electronic_Orders\MCE_Electronic_Orders\Controllers\MarketReportsController.cs'
    $txt = [System.IO.File]::ReadAllText($path, [System.Text.Encoding]::GetEncoding(1256))
    
    # Regex to match the faulty block
    $pattern = 'string\s+decodedBranchCode\s*=\s*DecodeBranchCode\(branchCode\);\s+int\s+branchNo\s*=\s*int\.Parse\(decodedBranchCode\);'
    
    # New content
    $replacement = 'string branchCodeFirstPart = branchCode.Split(''.'')[0];' + [Environment]::NewLine + '                    int branchNo = int.Parse(branchCodeFirstPart);'
    
    if ($txt -match $pattern) {
        $txt = $txt -replace $pattern, $replacement
        [System.IO.File]::WriteAllText($path, $txt, [System.Text.Encoding]::UTF8)
        Write-Host "Fixed successfully"
    } else {
        Write-Host "Pattern not found"
        # Debug
        if ($txt -match 'DecodeBranchCode') { Write-Host "Found DecodeBranchCode but regex mismatch" }
    }
} catch {
    Write-Host "Error: $_"
}
