namespace TienLinh;
public static class Wardrobe
{
    public const int RealmItems=4;
    public static bool Available(int id,int realm) =>
        id>=0 && (id<RealmItems ? id<=realm : id<8);
}
