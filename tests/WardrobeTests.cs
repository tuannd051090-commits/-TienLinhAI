using TienLinh;
using Xunit;
public class WardrobeTests
{
    [Fact]
    public void MixedEquipmentSurvivesReload(){
        using var db=new Store(":memory:");
        foreach(int dress in new[]{0,4,5,6,7})
        foreach(int sword in new[]{0,4,5,6,7}){
            db.Save(new Progress{Dress=dress,Sword=sword});
            var saved=db.Load();
            Assert.Equal((dress,sword),(saved.Dress,saved.Sword));
        }
        Assert.False(Wardrobe.Available(1,0));
        Assert.True(Wardrobe.Available(1,1));
        Assert.False(Wardrobe.Available(8,9));
    }
}
