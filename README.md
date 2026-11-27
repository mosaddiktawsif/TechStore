\# TechStore (VS Code + XAMPP / phpMyAdmin)



C# WinForms (.NET) app. Database: MySQL managed with phpMyAdmin. Windows only. The project was mainly made on .Network Framework using the language C#. The project then coverted to run in VScode and using phpMyadmin as database. The whole project shifting was done with the help of Artificial Intelligence.



\## Setup



1\. Install .NET 8 SDK (x64) - https://dotnet.microsoft.com/download/dotnet/8.0

2\. Install XAMPP - https://www.apachefriends.org

3\. Install VS Code + the "C#" extension (ms-dotnettools.csharp)

4\. XAMPP Control Panel: Start \*\*Apache\*\* and \*\*MySQL\*\*

5\. Open http://localhost/phpmyadmin -> Import -> choose `TechStore.sql` -> Go

6\. Open the `TechStore` folder in VS Code

7\. Terminal: `dotnet run` (or press F5)

8\. Login: admin / admin



\## Database settings



Edit `Db.cs` (`ConnectionString`) if your port / user / password differ from XAMPP defaults

(Server=127.0.0.1; Port=3306; User=root; empty password).





