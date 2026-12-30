namespace UmaSpacing;
public sealed partial class Driver {
 internal readonly record struct Stride(int Start,int Bonus,int Run,int Rest);
 internal static Stride StrideFor(string name)=>name switch{
  "Oguri Cap"=>new(17,14,7,3),
  "Tamamo Cross"=>new(13,24,6,2),
  "Agnes Tachyon"=>new(24,12,4,4),
  "Inari One"=>new(12,22,5,2),
  "Symboli Rudolf"=>new(21,12,5,4),
  "Gold Ship"=>new(17,19,5,3),
  "Stay Gold"=>new(32,10,4,5),
  "Orfevre"=>new(14,21,6,2),
  "Hishi Amazon"=>new(15,16,5,3),
  "Daiwa Scarlet"=>new(17,17,5,3),
  "T.M. Opera O"=>new(23,11,6,4),
  "Tokai Teio"=>new(12,25,5,2),
  "Narita Brian"=>new(27,13,5,4),
  "Manhattan Cafe"=>new(34,10,4,5),
  "Rice Shower"=>new(28,14,3,5),
  "Sakura Chiyono O"=>new(15,20,6,3),
  _=>new(24,0,4,4)
 };
}
