using './main.bicep'

param location = 'eastus2'
param environment = 'dev'
param sqlAdminLogin = 'sqladmin'
// REQUIRED: Provide a strong password before deploying. Azure SQL requires at least 8 characters
// including uppercase, lowercase, digit, and special character.
// Do NOT commit a real password here — use: az deployment group create --parameters sqlAdminPassword=<value>
param sqlAdminPassword = '' // <-- fill in before deployment
