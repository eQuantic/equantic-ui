using eQuantic.UI.Conformance.Tests.Infrastructure;
using Xunit;

namespace eQuantic.UI.Conformance.Tests;

/// <summary>
/// A framework exception's message is composed as .NET composes it (#558): its own text where no
/// message, or a null one, was given, then the parameter's name, the actual value and a disposed
/// object's name. The constructor's arguments were read by position: the one argument of
/// <c>new ArgumentNullException(nameof(x))</c> was taken for the message, so a page showing
/// <c>e.Message</c> showed the parameter's name, and the parameter name never reached a message.
/// </summary>
public class ExceptionMessageConformanceTests
{
    private static string Thrown(string creation) =>
        $"try {{ throw {creation}; }} catch (Exception e) {{ return e.Message; }}";

    [SkippableTheory]
    [InlineData("new ArgumentNullException(\"x\")")]                              // "Value cannot be null. (Parameter 'x')"
    [InlineData("new ArgumentNullException(\"x\", \"gone\")")]                    // "gone (Parameter 'x')"
    [InlineData("new ArgumentNullException()")]                                   // "Value cannot be null."
    [InlineData("new ArgumentException(\"bad\", \"x\")")]                        // "bad (Parameter 'x')"
    [InlineData("new ArgumentException(\"bad\")")]                                // "bad"
    [InlineData("new ArgumentException()")]                                       // "Value does not fall within the expected range."
    [InlineData("new ArgumentException(null, \"x\")")]                            // "Value does not fall within the expected range. (Parameter 'x')"
    [InlineData("new ArgumentOutOfRangeException(\"x\")")]                        // "Specified argument was out of the range of valid values. (Parameter 'x')"
    [InlineData("new ArgumentOutOfRangeException(\"x\", \"too big\")")]           // "too big (Parameter 'x')"
    [InlineData("new ArgumentOutOfRangeException(message: \"m\", paramName: \"p\")")] // "m (Parameter 'p')": by its parameters
    [InlineData("new InvalidOperationException()")]                               // "Operation is not valid due to the current state of the object."
    [InlineData("new InvalidOperationException(\"io\", new FormatException())")]  // "io"
    [InlineData("new NotSupportedException()")]                                   // "Specified method is not supported."
    [InlineData("new NotImplementedException()")]                                 // "The method or operation is not implemented."
    [InlineData("new FormatException()")]                                         // "One of the identified items was in an invalid format."
    [InlineData("new KeyNotFoundException()")]                                    // "The given key was not present in the dictionary."
    [InlineData("new Exception()")]                                               // "Exception of type 'System.Exception' was thrown."
    [InlineData("new Exception(\"plain\")")]                                      // "plain"
    // A message .NET builds from the other arguments.
    [InlineData("new AggregateException(new FormatException(\"f\"))")]            // "One or more errors occurred. (f)"
    [InlineData("new AggregateException(new FormatException(\"a\"), new InvalidOperationException(\"b\"))")] // "One or more errors occurred. (a) (b)"
    [InlineData("new AggregateException(\"msg\", new[] { new FormatException(\"a\") })")] // "msg (a)": the array as it is
    [InlineData("new TypeInitializationException(\"App.T\", null)")]           // "The type initializer for 'App.T' threw an exception."
    [InlineData("new TypeInitializationException(null, null)")]                // "The type initializer for '' threw an exception."
    [InlineData("new AggregateException(new FormatException(\"0\"), new FormatException(\"1\"), new FormatException(\"2\"), new FormatException(\"3\"), new FormatException(\"4\"), new FormatException(\"5\"), new FormatException(\"6\"), new FormatException(\"7\"), new FormatException(\"8\"), new FormatException(\"9\"), new FormatException(\"10\"))")] // "… (9) (10)": eleven arguments
    // Each constructor's own text, read from .NET: a type's base has another, and the same type's
    // parameterless constructor and its null message can write two.
    [InlineData("new System.Threading.Tasks.TaskCanceledException()")]         // "A task was canceled.", not its base's
    [InlineData("new PlatformNotSupportedException()")]                        // "Operation is not supported on this platform."
    [InlineData("new RankException()")]                                        // "Attempted to operate on an array with the incorrect number of dimensions."
    [InlineData("new System.Globalization.CultureNotFoundException()")]        // "Culture is not supported."
    [InlineData("new ApplicationException()")]                                 // "Error in the application."
    [InlineData("new SystemException()")]                                      // "System error."
    [InlineData("new SystemException(null)")]                                  // "Exception of type 'System.SystemException' was thrown."
    [InlineData("new System.Threading.LockRecursionException()")]              // "Exception of type 'System.Threading.LockRecursionException' was thrown."
    public void AMessage_IsComposedAsDotNet(string creation)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(Thrown(creation));
    }

    /// <summary>The actual value and a disposed object's name go on a line of their own, which .NET
    /// writes with the host's newline and the runtime with the SDK's.</summary>
    [SkippableTheory]
    [InlineData("new ArgumentOutOfRangeException(\"x\", 5, \"too big\")")]        // "too big (Parameter 'x')\nActual value was 5."
    [InlineData("new ArgumentOutOfRangeException(\"x\", true, \"m\")")]           // "m (Parameter 'x')\nActual value was True."
    [InlineData("new ObjectDisposedException(\"thing\")")]                        // "Cannot access a disposed object.\nObject name: 'thing'."
    public void AMessageOnTwoLines_IsComposedAsDotNet(string creation)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNetExceptTheHostsNewline(Thrown(creation),
            ".NET ends the message's first line with Environment.NewLine");
    }

    /// <summary>The members read what the constructor was handed.</summary>
    [SkippableTheory]
    [InlineData("try { throw new ArgumentException(\"bad\", \"x\"); } catch (ArgumentException e) { return e.ParamName; }")]                  // "x"
    [InlineData("try { throw new ArgumentNullException(\"y\"); } catch (ArgumentException e) { return e.ParamName; }")]                       // "y"
    [InlineData("try { throw new ArgumentOutOfRangeException(\"x\", 5, \"m\"); } catch (ArgumentOutOfRangeException e) { return e.ActualValue; }")] // 5
    [InlineData("try { throw new InvalidOperationException(\"io\", new FormatException(\"inner\")); } catch (Exception e) { return e.InnerException.Message; }")] // "inner"
    [InlineData("try { throw new ArgumentException(\"bad\"); } catch (ArgumentException e) { return e.ParamName == null; }")]                 // true
    [InlineData("try { throw new AggregateException(new FormatException(\"f\")); } catch (AggregateException e) { return e.InnerException.Message; }")] // "f": the first inner one
    // A message that is null when it runs falls back to its constructor's text, as .NET's does.
    [InlineData("string m = null; try { throw new InvalidOperationException(m); } catch (Exception e) { return e.Message; }")] // "Operation is not valid due to the current state of the object."
    [InlineData("string m = null; try { throw new SystemException(m); } catch (Exception e) { return e.Message; }")]          // "Exception of type 'System.SystemException' was thrown."
    [InlineData("try { throw new TypeInitializationException(\"App.T\", null); } catch (TypeInitializationException e) { return e.TypeName; }")] // "App.T"
    // An argument exception the runtime throws on .NET's behalf names its parameter too.
    [InlineData("try { new List<int> { 1 }.CopyTo(new int[1], -1); return \"no\"; } catch (ArgumentOutOfRangeException e) { return e.ParamName; }")] // "arrayIndex"
    public void AMember_ReadsWhatTheConstructorTook(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }

    private static string Refused(string call) =>
        $"try {{ {call} return \"no\"; }} catch (ArgumentOutOfRangeException e) {{ return (e.ActualValue == null ? \"null\" : $\"{{e.ActualValue}}\") + \"|\" + e.ParamName + \"|\" + e.Message; }}";

    /// <summary>
    /// A value the runtime refuses on .NET's behalf is answered by <c>ActualValue</c> wherever the message states it, and
    /// is null where .NET states none (#2676): the throws wrote the message's last line by hand, so a page read a value in
    /// the text and null in the member.
    /// </summary>
    [SkippableTheory]
    [InlineData("new SortedSet<int> { 1 }.CopyTo(new int[1], -1);")]                          // -1|index
    [InlineData("new SortedSet<int> { 1 }.CopyTo(new int[1], 0, -2);")]                       // -2|count
    [InlineData("new HashSet<int> { 1, 2 }.TrimExcess(1);")]                                  // 1|capacity
    [InlineData("var q = new Queue<int>(); q.Enqueue(1); q.Enqueue(2); q.TrimExcess(1);")]    // 1|capacity
    [InlineData("var s = new Stack<int>(); s.Push(1); s.Push(2); s.TrimExcess(1);")]          // 1|capacity
    [InlineData("var s = new Stack<int>(); s.Push(1); s.CopyTo(new int[1], 3);")]             // 3|arrayIndex
    [InlineData("var q = new Queue<int>(); q.Enqueue(1); q.CopyTo(new int[1], 3);")]          // null|arrayIndex: a queue states none
    [InlineData("var l = new LinkedList<int>(); l.AddLast(1); l.CopyTo(new int[1], 3);")]     // 3|index
    [InlineData("new List<int> { 1 }.CopyTo(new int[1], -1);")]                               // -1|destinationIndex or arrayIndex
    [InlineData("new List<int> { 1, 2 }.CopyTo(-1, new int[2], 0, 1);")]                      // -1|sourceIndex
    [InlineData("new List<int> { 1, 2 }.CopyTo(0, new int[2], 0, -1);")]                      // -1|length
    [InlineData("string.Join(\",\", new[] { \"a\", \"b\" }, -1, 1);")]                       // -1|startIndex
    [InlineData("string.Join(\",\", new[] { \"a\", \"b\" }, 2, 1);")]                        // 2|startIndex
    [InlineData("\"a,b\".Split(',', -1);")]                                                   // -1|count
    [InlineData("string.Compare(\"abc\", 0, \"abd\", 0, -1);")]                               // -1|length
    [InlineData("new StringBuilder(\"abc\").Remove(-1, 1);")]                                 // -1|startIndex
    [InlineData("new StringBuilder(-5);")]                                                    // -5|capacity
    [InlineData("new StringBuilder(0, 0);")]                                                  // 0|maxCapacity
    [InlineData("new StringBuilder(\"abc\").ToString(1, 9);")]                                // null|length: .NET states none
    [InlineData("Convert.ToBase64String(new byte[] { 1, 2 }, -1, 1);")]                       // -1|offset
    [InlineData("Convert.ToBase64String(new byte[] { 1, 2 }, 2, 1);")]                        // 2|offset
    [InlineData("int a = -1; new HashSet<int> { 1, 2 }.TrimExcess(a / 2);")]                   // 0|capacity, computed as -0
    [InlineData("int a = -1; new StringBuilder(0, a / 2);")]                                   // 0|maxCapacity, computed as -0
    [InlineData("new List<int>(-1);")]                                                        // null|capacity: .NET states none
    public void AValueTheRuntimeRefuses_IsAnsweredByActualValue(string call)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNetExceptTheHostsNewline(Refused(call),
            ".NET ends the message's first line with Environment.NewLine");
    }

    /// <summary>
    /// The vocabulary's twins refuse as the C# constructors do, their <c>ActualValue</c> included (#2676). A float is
    /// held with its type: -0.1f is not exact in binary, so the bare number wrote a double's digits.
    /// </summary>
    [SkippableTheory]
    [InlineData("_ = new UploadPolicy(\"models\", [], 0);")]                                    // 0|maxSize
    [InlineData("_ = new UploadedFile(\"id\", \"a.stl\", \"model/stl\", -1, \"models\");")]     // -1|size
    [InlineData("_ = new BoxConstraints(-0.1f);")]                                            // -0.1|minWidth
    [InlineData("_ = new BoxConstraints(0.3f, 0.1f);")]                                       // 0.1|maxWidth
    [InlineData("_ = new BoxConstraints(0, 1, float.NaN);")]                                  // NaN|minHeight
    public void AValueTheVocabularyRefuses_IsAnsweredByActualValue(string call)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertVocabularyStatementsSameAsDotNetExceptTheHostsNewline(Refused(call),
            ".NET ends the message's first line with Environment.NewLine");
    }

    /// <summary>An <c>int</c> has one zero, and JavaScript computes two: a quotient or a remainder that is zero is taken
    /// where the runtime refuses a negative one, as .NET takes it.</summary>
    [SkippableTheory]
    [InlineData("int a = 3, b = 4; return new StringBuilder(\"abc\").Remove((a - b) / 2, 1).ToString();")]          // bc
    [InlineData("int a = -4; return new StringBuilder(\"abc\").ToString(a % 2, 2);")]                              // ab
    [InlineData("int a = -1; return string.Join(\",\", new[] { \"a\", \"b\" }, a / 2, 2);")]                       // a,b
    [InlineData("int a = -1; return \"a,b\".Split(',', a / 2).Length;")]                                           // 0
    [InlineData("int a = -1; return string.Compare(\"abc\", a / 2, \"abd\", a / 2, 2, StringComparison.Ordinal);")] // 0
    [InlineData("int a = -1; return Convert.ToBase64String(new byte[] { 1, 2 }, a / 2, 1);")]                      // AQ==
    [InlineData("int a = -1; var into = new int[1]; new SortedSet<int> { 7 }.CopyTo(into, a / 2); return into[0];")] // 7
    [InlineData("int a = -1; var into = new int[1]; new List<int> { 7 }.CopyTo(a / 2, into, a / 2, 1); return into[0];")] // 7
    public void AZeroTheBrowserComputesAsNegative_IsAZero(string statements)
    {
        Skip.IfNot(JsExecutor.IsAvailable, "No JS engine available.");
        ConformanceRunner.AssertStatementsSameAsDotNet(statements);
    }
}
