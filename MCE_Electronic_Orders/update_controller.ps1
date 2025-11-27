# Read the file
$content = Get-Content 'Controllers\AccountController.cs' -Raw

# 1. Add using statement after line 1
$content = $content -replace '(using MCE_Electronic_Orders\.Models;)', "`$1`r`nusing MCE_Electronic_Orders.Services;"

# 2. Add field after _configuration
$content = $content -replace '(private readonly IConfiguration _configuration;)', "`$1`r`n        private readonly IOtpService _otpService;"

# 3. Update constructor signature
$content = $content -replace 'public AccountController\(UserManager<AppUser> userMgr, SignInManager<AppUser> signinMgr, IConfiguration configuration\)', 'public AccountController(UserManager<AppUser> userMgr, SignInManager<AppUser> signinMgr, IConfiguration configuration, IOtpService otpService)'

# 4. Add assignment in constructor
$content = $content -replace '(_configuration = configuration;)', "`$1`r`n            _otpService = otpService;"

# 5. Add methods before closing braces
$methods = Get-Content 'Controllers\AccountController_OTP_Methods.txt' -Raw
# Remove comments from methods file
$methods = $methods -replace '(?m)^//.*$', '' -replace '(?m)^\s*$\n', ''
$content = $content -replace '(\s+public IActionResult ResetPasswordConfirmation\(\)\s+\{\s+return View\(\);\s+\}\s+)\}\s*\}', "`$1`r`n$methods`r`n    }`r`n}"

# Write back
Set-Content 'Controllers\AccountController.cs' -Value $content -NoNewline

Write-Host "AccountController.cs updated successfully!"
