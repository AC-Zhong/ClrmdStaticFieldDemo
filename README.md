# CLRMD Static Field Reading Issue - Reproduction Demo

This repository contains a minimal reproduction case for the issue where CLRMD fails to read static field values from .NET 10 dump files on Linux.

**Related Issues:**
- [#1302 - Unable to Read ClrThreadStaticField Values on Linux](https://github.com/microsoft/clrmd/issues/1302)

## Problem Description

When analyzing a .NET 10 dump file using CLRMD 4.0.0-beta.24360.3:

1. `ClrStaticField.ReadStruct()` returns an `IClrValue` where `.Type` is `null`
2. `ClrStaticField.ReadObject()` may also return unexpected null types
3. This issue does **NOT** occur with .NET 8 dump files

## Environment

- **CLRMD Version:** 4.0.0-beta.24360.3
- **Target .NET Versions:** .NET 8.0 (works) vs .NET 10.0 (fails)
- **TargetApp Platform:** Linux
- **Analyzer Platform:** Windows
- **Analyzer Runtime:** .NET 8.0

## Project Structure

```
ClrmdStaticFieldDemo/
├── TargetApp/           # Application with static fields (multi-target: net8.0, net10.0)
│   ├── Program.cs
│   └── TargetApp.csproj
├── Analyzer/            # CLRMD analyzer to read static fields (Windows)
│   ├── Program.cs
│   └── Analyzer.csproj
└── README.md
```

## Reproduction Steps

### Step 1: Build the Projects (on Windows)

```powershell
# Build TargetApp for both .NET 8 and .NET 10
cd TargetApp
dotnet build -f net8.0
dotnet build -f net10.0

# Build Analyzer
cd ..\Analyzer
dotnet build
```

### Step 2: Upload TargetApp to Linux and Generate Dump Files

Upload `TargetApp/bin/Debug/net8.0/` and `TargetApp/bin/Debug/net10.0/` directories to Linux, then:

```bash
# Run .NET 8 version
cd net8.0
dotnet TargetApp.dll &
PID_NET8=$!

# Generate dump using dotnet-dump
dotnet-dump collect -p $PID_NET8 -o dump_net8.dmp

# Kill the process
kill $PID_NET8

# Run .NET 10 version
cd ../net10.0
dotnet TargetApp.dll &
PID_NET10=$!

# Generate dump using dotnet-dump
dotnet-dump collect -p $PID_NET10 -o dump_net10.dmp

# Kill the process
kill $PID_NET10
```

### Step 3: Download Dumps to Windows and Analyze

Download `dump_net8.dmp` and `dump_net10.dmp` from Linux to Windows, then:

```powershell
cd Analyzer\bin\Debug\net8.0

# Analyze .NET 8 dump (should work)
.\Analyzer.exe C:\path\to\dump_net8.dmp

# Analyze .NET 10 dump (should show errors)
.\Analyzer.exe C:\path\to\dump_net10.dmp
```

## Results

### .NET 8 Dump (Working ✅)

```
=== Static Fields ===

Field: StaticString
  Type: System.String
  ReadObject() Address: 0x7F1234567890
  ReadObject() Type: System.String
  Value: "Hello from .NET!"

Field: StaticInt
  Type: System.Int32
  ReadStruct() Address: 0x7F1234567800
  ReadStruct() Type: System.Int32
  Value: 42
```

### .NET 10 Dump (Error ❌)

```
=== Static Fields ===

Field: StaticString
  Type: System.String
  ReadObject() Address: 0x0
  ReadObject() IsNull: True
  ERROR: Field value appears null when it should not be!

Field: StaticInt
  Type: System.Int32
  ReadStruct() Address: 0x7F1234567800
  ReadStruct() Type: <null>
  ERROR: ReadStruct().Type is null! This is the bug.
```

## Conclusion

CLRMD 4.0.0-beta.24360.3 cannot correctly read static field values from .NET 10 dump files generated on Linux. The same code works correctly with .NET 8 dump files.

## System Information

```bash
# .NET SDK version
dotnet --version

# .NET runtimes installed
dotnet --list-runtimes

# Linux: OS info
cat /etc/os-release
uname -a

# Windows: OS info
[System.Environment]::OSVersion
```