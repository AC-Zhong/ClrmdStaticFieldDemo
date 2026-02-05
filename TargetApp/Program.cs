using System;
using System.Threading;

namespace TargetApp;

/// <summary>
/// Demo application with various static fields for CLRMD analysis testing.
/// This program is used to generate dump files for reproducing static field reading issues.
/// </summary>
public static class Program
{
    public static void Main(string[] args)
    {
        // Initialize all static fields
        TestClass.Initialize();
        
        Console.WriteLine("=== TargetApp for CLRMD Static Field Test ===");
        Console.WriteLine();
        Console.WriteLine("Static field values:");
        Console.WriteLine($"  StaticString: {TestClass.StaticString}");
        Console.WriteLine($"  StaticInt: {TestClass.StaticInt}");
        Console.WriteLine($"  StaticLong: {TestClass.StaticLong}");
        Console.WriteLine($"  StaticDouble: {TestClass.StaticDouble}");
        Console.WriteLine($"  StaticBool: {TestClass.StaticBool}");
        Console.WriteLine($"  StaticDateTime: {TestClass.StaticDateTime}");
        Console.WriteLine($"  StaticObject: {TestClass.StaticObject}");
        Console.WriteLine($"  StaticNullableInt: {TestClass.StaticNullableInt}");
        Console.WriteLine();
        Console.WriteLine("Press Enter to exit (or generate dump before exiting)...");
        Console.ReadLine();
    }
}

/// <summary>
/// Test class containing various static fields
/// </summary>
public static class TestClass
{
    // Reference types
    public static string StaticString = null!;
    public static object? StaticObject;
    
    // Value types
    public static int StaticInt;
    public static long StaticLong;
    public static double StaticDouble;
    public static bool StaticBool;
    public static DateTime StaticDateTime;
    
    // Nullable value types
    public static int? StaticNullableInt;
    
    // Auto-property with backing field
    public static string? StaticProperty { get; set; }
    
    // ThreadLocal field (related to issue #1302)
    public static readonly ThreadLocal<string> ThreadLocalString = new();
    
    public static void Initialize()
    {
        StaticString = "Hello from .NET!";
        StaticInt = 42;
        StaticLong = 1234567890123456789L;
        StaticDouble = 3.14159265358979;
        StaticBool = true;
        StaticDateTime = new DateTime(2026, 2, 4, 18, 0, 0);
        StaticObject = new { Name = "TestObject", Value = 100 };
        StaticNullableInt = 999;
        StaticProperty = "PropertyValue";
        ThreadLocalString.Value = "ThreadLocalValue";
    }
}
