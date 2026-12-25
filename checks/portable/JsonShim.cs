// TEST ONLY: the Windows build uses System.Web.Extensions.JavaScriptSerializer.
// This adapter allows non-UI logic and cache fixture tests on Linux; it does
// not prove Framework JSON interop, WinRT activation, named pipes or playback.
namespace System.Web.Script.Serialization {
 public sealed class ScriptIgnoreAttribute : System.Attribute {}
 public sealed class JavaScriptSerializer {
  public int MaxJsonLength{get;set;}
  public int RecursionLimit{get;set;}
  static readonly System.Text.Json.JsonSerializerOptions Options=new(){IncludeFields=true};
  public string Serialize(object value)=>System.Text.Json.JsonSerializer.Serialize(value,Options);
  public T Deserialize<T>(string value)=>System.Text.Json.JsonSerializer.Deserialize<T>(value,Options);
 }
}
