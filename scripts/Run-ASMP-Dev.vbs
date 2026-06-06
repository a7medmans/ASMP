' تشغيل ASMP: يطلب صلاحية مسؤول مرة واحدة (UAC) ثم يعطّل SAC ويشغّل API + الواجهة
Set sh = CreateObject("Shell.Application")
scriptDir = CreateObject("Scripting.FileSystemObject").GetParentFolderName(WScript.ScriptFullName)

' الواجهة (بدون صلاحيات)
sh.ShellExecute "cmd.exe", "/k cd /d """ & scriptDir & "\..\frontend\web"" && npm run dev", "", "", 1

' API + تعطيل SAC (مسؤول)
sh.ShellExecute "powershell.exe", "-ExecutionPolicy Bypass -NoExit -File """ & scriptDir & "\disable-sac-and-start-api.ps1""", "", "runas", 1
