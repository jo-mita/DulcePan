@echo off
title DulcePan - Iniciando
cd /d "%~dp0"

echo.
echo  DulcePan se va a abrir en 3 ventanas MINIMIZADAS en la barra de tareas:
echo     "DulcePan API (NO CERRAR)"     - el servidor y la base de datos
echo     "DulcePan POS (NO CERRAR)"     - la pagina de los empleados
echo     "DulcePan Tienda (NO CERRAR)"  - la pagina de los clientes
echo.
echo  Mientras esas ventanas esten abiertas, el sistema funciona.
echo  Si las cierras, las paginas dejan de cargar. Para volver a usarlo, abre este archivo otra vez.
echo.

rem Si DulcePan ya estaba abierto, se cierra primero para arrancar la version nueva
taskkill /F /T /FI "WINDOWTITLE eq DulcePan API*" >nul 2>&1
taskkill /F /T /FI "WINDOWTITLE eq DulcePan POS*" >nul 2>&1
taskkill /F /T /FI "WINDOWTITLE eq DulcePan Tienda*" >nul 2>&1
timeout /t 2 /nobreak >nul
start "DulcePan API (NO CERRAR)" /min cmd /k "cd /d "%~dp0DulcePan.API" && dotnet run --launch-profile http"
start "DulcePan POS (NO CERRAR)" /min cmd /k "cd /d "%~dp0DulcePan.Web" && (if not exist node_modules\.bin\vite.cmd call npm install) && call npm run dev"
start "DulcePan Tienda (NO CERRAR)" /min cmd /k "cd /d "%~dp0DulcePan.Tienda" && (if not exist node_modules\.bin\vite.cmd call npm install) && call npm run dev"

echo  Esperando a que todo arranque (la primera vez tarda mas)...
timeout /t 25 /nobreak >nul
start "" http://localhost:5173
start "" http://localhost:5174

echo.
echo  Listo:
echo     POS (empleados):        http://localhost:5173
echo     Tienda web (clientes):  http://localhost:5174
echo.
echo  Esta ventana ya se puede cerrar.
pause
