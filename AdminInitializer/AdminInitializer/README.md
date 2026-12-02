# Admin initializer
## Overview
This project contains a script to put an user on Firebase with the **admin** role.

---
## Requirements
- C# .net 10
- A firebase project available
---
## Before to run
1. Get the service account key from the firebase project. If you already have a service account key, skip this step. To get this key, follow the instructions from the [official firebase documentation](https://firebase.google.com/docs/admin/setup#c).
2. Configure the environment variable `GOOGLE_APPLICATION_CREDENTIALS` in your device. To do this, run the following command:
### Linux
```bash
echo 'export GOOGLE_APPLICATION_CREDENTIALS="/path/to/service-account-file.json"' >> ~/.bashrc
```
### Windows
```powershell
$env:GOOGLE_APPLICATION_CREDENTIALS="C:\path\to\service-account-file.json"
```
3. Add a new user since the firebase terminal in the authentication section:
![img1.png](docs/img1.png)
![img2.png](docs/img2.png)
4. Get the projectId of the firebase project from configuration.

## How to run
1. Run the following command:
```bash
dotnet run <projectId> <email> 
```
The arguments `projectId` and `email` are the project id from firebase and the email of the user previously registered.

## Notes
The current name of the role is `Admin`. Keep it in mind if there any change in the name of the role.
