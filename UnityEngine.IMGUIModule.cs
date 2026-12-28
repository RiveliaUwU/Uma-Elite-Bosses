namespace UnityEngine {
 public enum EventType {Repaint=7}
 public class Event { public static Event current{get;}=new Event(); public EventType type{get;set;} }
 public class GUIContent {public string text; public GUIContent(string s){text=s;}}
 public class GUIStyle {public void Draw(Rect r,GUIContent content,bool hover,bool active,bool on,bool focus){}}
 public class GUISkin {public GUIStyle toggle{get;}=new GUIStyle();public GUIStyle button{get;}=new GUIStyle();public GUIStyle box{get;}=new GUIStyle();public GUIStyle horizontalSlider{get;}=new GUIStyle();public GUIStyle horizontalSliderThumb{get;}=new GUIStyle();}
 public static class GUI {
  public static GUISkin skin{get;}=new GUISkin();
  public static string Click;
  public static float? Drag;
  public static bool Button(Rect r,GUIContent c,GUIStyle s)=>Click==c.text;
  public static float HorizontalSlider(Rect r,float n,float min,float max,GUIStyle track,GUIStyle thumb)=>Drag??n;
 }
}
