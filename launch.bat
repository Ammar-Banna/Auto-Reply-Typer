::[Bat To Exe Converter]
::
::YAwzoRdxOk+EWAjk
::fBw5plQjdCyDJGyX8VAjFBlVGAWPAES0A5EO4f7+086CsUYJW/IDwEhiPg1tmCqrLf0szV9tbr3jfHPGtf/hnKps1+WMYC4CD4A8039NC8Ch8pEwAvLZW92zPodoW5Lf2BvQXXvJ7yS/6EzDlqYf7XH8UadAHGDuoQ==
::YAwzuBVtJxjWCl3EqQJgSA==
::ZR4luwNxJguZRRnk
::Yhs/ulQjdF+5
::cxAkpRVqdFKZSTk=
::cBs/ulQjdF+5
::ZR41oxFsdFKZSDk=
::eBoioBt6dFKZSDk=
::cRo6pxp7LAbNWATEpCI=
::egkzugNsPRvcWATEpCI=
::dAsiuh18IRvcCxnZtBJQ
::cRYluBh/LU+EWAnk
::YxY4rhs+aU+JeA==
::cxY6rQJ7JhzQF1fEqQJQ
::ZQ05rAF9IBncCkqN+0xwdVs0
::ZQ05rAF9IAHYFVzEqQJQ
::eg0/rx1wNQPfEVWB+kM9LVsJDGQ=
::fBEirQZwNQPfEVWB+kM9LVsJDGQ=
::cRolqwZ3JBvQF1fEqQJQ
::dhA7uBVwLU+EWDk=
::YQ03rBFzNR3SWATElA==
::dhAmsQZ3MwfNWATElA==
::ZQ0/vhVqMQ3MEVWAtB9wSA==
::Zg8zqx1/OA3MEVWAtB9wSA==
::dhA7pRFwIByZRRnk
::Zh4grVQjdCyDJGyX8VAjFBlVGAWPAES0A5EO4f7+086CsUYJW/IDwEhiPg1tmCqrLf0szV9tbr3jfHPGtf/hnKps1+WMYC4CD4A8039NC8Ch8pEwAvLZW92zPodoW5Lf2BvQXXvJ75h5RalGfB3aab9HlhHHVdsmeEjQ8nDkROgMr/EOI1ntg7jrc7iJ
::YB416Ek+ZG8=
::
::
::978f952a14a936cc963da21a135fa983
@echo off
setlocal

:: احصل على مسار مجلد الباتش
set "scriptDir=%~dp0"

:: شغل ملف PowerShell
powershell -ExecutionPolicy Bypass -File "%scriptDir%data\starter.ps1"

endlocal
