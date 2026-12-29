namespace TienLinh;

public enum Intent { Rest, Sleep, Greet, Assist, Study, Roam, Cast, Visit, Perch, Glide, Cursor, Meditate }

public sealed class Routine
{
    long nextAssist, nextCursor, nextBlink, nextCast;
    bool sleeping;
    long lastRelease=-10000;
    int releases;

    public bool Impatient(long now){
        releases=now-lastRelease<=2500?releases+1:1;
        lastRelease=now;
        if(releases<3)return false;
        releases=0;return true;
    }

    public bool Blink(long now){
        if(now<nextBlink)return false;
        nextBlink=now+4100;
        return true;
    }

    public Intent Decide(long now,bool quiet,bool inactive,bool working,bool nearby,int roll){
        if(quiet){sleeping=false;return Intent.Meditate;}
        if(inactive){sleeping=true;return Intent.Sleep;}
        if(sleeping){sleeping=false;return Intent.Greet;}
        if(nearby&&now>=nextCursor){
            nextCursor=now+45000;
            return Intent.Greet;
        }
        if(working&&now>=nextAssist){
            nextAssist=now+90000;
            return Intent.Assist;
        }
        if((roll==6||roll==8)&&now>=nextCast){
            nextCast=now+22000;
            return Intent.Cast;
        }
        return roll switch {
            0=>Intent.Study,1=>Intent.Visit,2=>Intent.Perch,3=>Intent.Glide,
            4=>Intent.Rest,5=>Intent.Meditate,7=>Intent.Cursor,
            _=>Intent.Roam
        };
    }
}
