using System;
using Microsoft.Diagnostics.Runtime;

namespace Analyzer;

/// <summary>
/// CLRMD Analyzer to read static fields from dump files.
/// This demonstrates the issue with reading static fields on .NET 10 / Linux.
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        if (args.Length == 0)
        {
            Console.WriteLine("Usage: Analyzer <dump_file_path>");
            Console.WriteLine();
            Console.WriteLine("Example:");
            Console.WriteLine("  Analyzer core_net8.dump");
            Console.WriteLine("  Analyzer core_net10.dump");
            return;
        }

        var dumpPath = args[0];
        if (!File.Exists(dumpPath))
        {
            Console.WriteLine($"Error: File not found: {dumpPath}");
            return;
        }

        Console.WriteLine($"=== CLRMD Static Field Analyzer ===");
        Console.WriteLine($"CLRMD Version: {typeof(ClrRuntime).Assembly.GetName().Version}");
        Console.WriteLine($"Dump File: {dumpPath}");
        Console.WriteLine();

        try
        {
            using var target = DataTarget.LoadDump(dumpPath);
            
            Console.WriteLine($"Target Platform: {target.DataReader.TargetPlatform}");
            Console.WriteLine($"Target Architecture: {target.DataReader.Architecture}");
            Console.WriteLine();

            foreach (var clrInfo in target.ClrVersions)
            {
                Console.WriteLine($"CLR Version: {clrInfo.Version}");
                Console.WriteLine($"CLR Flavor: {clrInfo.Flavor}");
                Console.WriteLine();
            }

            var runtime = target.ClrVersions.First().CreateRuntime();
            var domain = runtime.AppDomains.First();

            Console.WriteLine("Searching for TestClass...");
            Console.WriteLine();

            // Find TestClass type
            ClrType? testClassType = null;
            foreach (var module in runtime.EnumerateModules())
            {
                var type = module.GetTypeByName("TargetApp.TestClass");
                if (type != null)
                {
                    testClassType = type;
                    break;
                }
            }

            if (testClassType == null)
            {
                Console.WriteLine("Error: Could not find TargetApp.TestClass");
                return;
            }

            Console.WriteLine($"Found: {testClassType.Name}");
            Console.WriteLine($"Module: {testClassType.Module?.Name}");
            Console.WriteLine();

            Console.WriteLine("=== Static Fields ===");
            Console.WriteLine();

            foreach (var field in testClassType.StaticFields)
            {
                Console.WriteLine($"Field: {field.Name}");
                Console.WriteLine($"  Type: {field.Type?.Name ?? "<null>"}");
                Console.WriteLine($"  IsValueType: {field.Type?.IsValueType}");
                Console.WriteLine($"  ElementType: {field.Type?.ElementType}");

                try
                {
                    if (field.Type == null)
                    {
                        Console.WriteLine($"  ERROR: Field.Type is null!");
                        Console.WriteLine();
                        continue;
                    }

                    if (field.Type.IsValueType)
                    {
                        // 方法1: 使用 GetAddress 获取静态字段地址
                        var fieldAddress = field.GetAddress(domain);
                        Console.WriteLine($"  GetAddress(): 0x{fieldAddress:X}");
                        
                        // 方法2: 使用 ReadStruct 获取结构化值
                        var structValue = field.ReadStruct(domain);
                        Console.WriteLine($"  ReadStruct() Address: 0x{structValue.Address:X}");
                        Console.WriteLine($"  ReadStruct() Type: {structValue.Type?.Name ?? "<null>"}");
                        
                        if (structValue.Type == null)
                        {
                            Console.WriteLine($"  ERROR: ReadStruct().Type is null! This is the bug.");
                        }
                        
                        // 使用 GetAddress 返回的地址读取原始值
                        var reader = runtime.DataTarget.DataReader;
                        if (fieldAddress != 0)
                        {
                            switch (field.Type.ElementType)
                            {
                                case ClrElementType.Int32:
                                    Console.WriteLine($"  Value (via GetAddress): {reader.Read<int>(fieldAddress)}");
                                    break;
                                case ClrElementType.Int64:
                                    Console.WriteLine($"  Value (via GetAddress): {reader.Read<long>(fieldAddress)}");
                                    break;
                                case ClrElementType.Double:
                                    Console.WriteLine($"  Value (via GetAddress): {reader.Read<double>(fieldAddress)}");
                                    break;
                                case ClrElementType.Boolean:
                                    Console.WriteLine($"  Value (via GetAddress): {reader.Read<bool>(fieldAddress)}");
                                    break;
                                default:
                                    Console.WriteLine($"  Value: (complex struct)");
                                    break;
                            }
                        }
                        else
                        {
                            Console.WriteLine($"  ERROR: GetAddress() returned 0!");
                        }
                    }
                    else
                    {
                        var objValue = field.ReadObject(domain);
                        Console.WriteLine($"  ReadObject() Address: 0x{objValue.Address:X}");
                        Console.WriteLine($"  ReadObject() IsNull: {objValue.IsNull}");
                        Console.WriteLine($"  ReadObject() Type: {objValue.Type?.Name ?? "<null>"}");
                        
                        if (objValue.Type == null && !objValue.IsNull)
                        {
                            Console.WriteLine($"  ERROR: ReadObject().Type is null but object is not null! This is the bug.");
                        }
                        else if (objValue.Type?.IsString == true)
                        {
                            Console.WriteLine($"  Value: \"{objValue.AsString()}\"");
                        }
                    }
                }
                catch (Exception ex)
                {
                    Console.WriteLine($"  EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                }

                Console.WriteLine();
            }

            Console.WriteLine("=== Thread Static Fields ===");
            Console.WriteLine();

            foreach (var field in testClassType.ThreadStaticFields)
            {
                Console.WriteLine($"Field: {field.Name}");
                Console.WriteLine($"  Type: {field.Type?.Name ?? "<null>"}");

                foreach (var thread in runtime.Threads)
                {
                    try
                    {
                        var isInit = field.IsInitialized(thread);
                        var addr = field.GetAddress(thread);
                        
                        Console.WriteLine($"  Thread {thread.OSThreadId:X}:");
                        Console.WriteLine($"    IsInitialized: {isInit}");
                        Console.WriteLine($"    Address: 0x{addr:X}");
                        
                        if (addr == 0)
                        {
                            Console.WriteLine($"    ERROR: GetAddress() returned 0! This is related to issue #1302.");
                        }
                        else if (field.IsObjectReference)
                        {
                            var obj = field.ReadObject(thread);
                            Console.WriteLine($"    Value Type: {obj.Type?.Name ?? "<null>"}");
                        }
                    }
                    catch (Exception ex)
                    {
                        Console.WriteLine($"    EXCEPTION: {ex.GetType().Name}: {ex.Message}");
                    }
                }
                Console.WriteLine();
            }

            Console.WriteLine("=== Analysis Complete ===");
        }
        catch (Exception ex)
        {
            Console.WriteLine($"Fatal Error: {ex}");
        }
    }
}
