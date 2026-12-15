# Real-Time Collaborative Kanban Board (.NET)

This is my final project for the .NET course. It is a collaborative Kanban board web app built with ASP.NET Core MVC and MySQL (XAMPP).

## Features

- User registration and login (session based auth)
- Board CRUD (create, edit, delete, list)
- Board member roles: Owner, Editor, Viewer
- Columns and cards management
- Drag and drop cards between columns
- Real-time updates using SignalR
- Online presence indicator on board page
- Editing indicator when a user opens card edit
- Optimistic concurrency check using a ersion column on cards
- Activity log for card/board actions

## Tech Used

- ASP.NET Core MVC (.NET 10)
- SignalR for live synchronization
- MySQL database (XAMPP)
- MySqlConnector + manual ADO.NET
- Bootstrap for UI

## Database Setup

1. Start Apache and MySQL in XAMPP.
2. Open phpMyAdmin.
3. Import database.sql from the project root.
4. Check ppsettings.json and make sure the connection string matches your MySQL settings.

Default connection:

- Server: localhost
- Port: 3306
- Database: realtime_kanban_db
- User: root
- Password: (empty)

## Run the Project

Open the project in Visual Studio and run it, or use:

`ash
dotnet restore
dotnet run
`

Then open the shown local URL in browser.

## Demo Account

- Email: owner@demo.com
- Password: demo123

## Project Notes

- The board page uses SignalR to refresh connected clients when cards/columns change.
- Card move and edit operations check the card version to prevent silent overwrite conflicts.
- The main tables are users, oards, oard_members, columns, cards, and ctivity_logs.
