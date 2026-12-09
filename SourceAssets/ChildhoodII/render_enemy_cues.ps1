param([string]$ProjectRoot = (Join-Path $PSScriptRoot '../..'))
$ErrorActionPreference='Stop'
$root=(Resolve-Path -LiteralPath $ProjectRoot).Path
$out=Join-Path $root 'Assets/_Game/Floors/ChildhoodII/EnemySound'
Add-Type -TypeDefinition @'
using System;
using System.IO;
using System.Text;
using System.Security.Cryptography;

public static class ChildhoodIIEnemyCueSynthesis
{
    const int Rate=32000;
    const double Tau=Math.PI*2;
    static readonly string[] Names={"Puppet","Hollow","Twins","Grudge","Reflection","BrokenDoll"};
    static readonly string[] Actions={"Warn","Attack","Death"};
    static readonly double[,] Lengths={{.36,.32,.54},{.51,.42,.68},{.42,.43,.63},{.57,.49,.73},{.47,.33,.57},{.48,.38,.67}};
    static double Tone(double hz,double t) { return Math.Sin(Tau*hz*t); }
    static double Damp(double age,double hz,double rate) {
        return age<0 ? 0 : Tone(hz,age)*Math.Exp(-age*rate)*Math.Min(1,age*650);
    }
    static double Sweep(double low,double high,double len,double t,double bend) {
        return Math.Sin(Tau*(low*t+(high-low)*t*Math.Pow(t/len,bend)/(bend+1)));
    }
    static double Pulse(double t,double start,double width,double id) {
        return Math.Exp(-Math.Pow((t-start)/width,2))*(.76+.24*Tone(id,t));
    }
    static string StableId(string key) {
        using (var md5=MD5.Create()) {
            return BitConverter.ToString(md5.ComputeHash(Encoding.UTF8.GetBytes("family-portrait:childhood-ii-enemy-audio:v1:"+key))).Replace("-","").ToLowerInvariant();
        }
    }

    // All sounds generated from oscillators and seeded noise; no external samples.
    static double Sample(int foe,int action,double t,double len,double slow,double band,double edge) {
        double p=t/len, ramp=Math.Sin(Math.PI*p);
        bool warning=action==0, strike=action==1;
        switch (foe) {
            // Dry wood, taut string, trailing clacks.
            case 0:
                if(warning)return .24*Sweep(355,760,len,t,.85)*ramp+.32*Damp(t-.05,963,33)+.45*Damp(t-.22,727,35)+.14*edge*ramp;
                if(strike)return .53*Damp(t,133,30)+.31*Damp(t,865,41)+.31*Damp(t-.028,1228,56)+.33*edge*Math.Exp(-t*58);
                return .44*Damp(t,417,21)+.23*Damp(t-.16,602,24)+.16*Damp(t-.31,391,31)+.17*band*Math.Exp(-5*t);
            // Hollow lung and ceramic opening; airy instead of voice.
            case 1:
                if(warning)return (.40*band+.19*slow+.18*Sweep(104,180,len,t,2))*Math.Pow(p,1.3)*ramp;
                if(strike)return (.45*band+.16*edge)*Pulse(t,.075,.061,12)+.51*Sweep(176,63,len,t,.7)*Math.Exp(-t*9);
                return (.27*band+.15*slow)*Pulse(t,.26,.23,7)+.33*Sweep(125,43,len,t,.8)*Math.Exp(-t*5);
            // Alternating paired knocks/tones.
            case 2:
                if(warning)return .44*Damp(t-.064,645,19)+.41*Damp(t-.251,793,22)+.12*Tone(125,t)*ramp;
                if(strike)return .57*Damp(t,224,31)+.51*Damp(t-.117,262,28)+.42*edge*(Pulse(t,.017,.024,23)+Pulse(t,.126,.024,21));
                return .45*Damp(t,540,15)+.43*Damp(t-.18,473,16)+.16*Damp(t-.34,240,23);
            // Heavy engine plate.
            case 3:
                if(warning)return (.41*Sweep(57,153,len,t,1.2)+.18*Tone(112,t)+.34*slow)*(.32+.68*Tone(10,t)*Tone(10,t))*ramp;
                if(strike)return .63*Sweep(107,46,len,t,.67)*Math.Exp(-t*8)+.33*band*Math.Exp(-t*24)+.19*Damp(t-.072,266,25);
                return .45*Sweep(125,34,len,t,.7)*Math.Exp(-t*4)+.28*slow*(.82+.18*Tone(16,t))*ramp+.15*Damp(t-.12,391,15);
            // Thin glass chirps, two oscillators imply a reflected edge.
            case 4:
                if(warning)return (.25*Sweep(620,1300,len,t,1.15)+.22*Sweep(1340,694,len,t,1.05)+.12*edge)*ramp*(.76+.24*Tone(14,t));
                if(strike)return .36*Damp(t,1231,33)+.39*Damp(t,1579,43)+.19*Damp(t-.055,996,25)+.29*edge*Math.Exp(-t*45);
                return .31*Damp(t,1323,13)+.26*Damp(t,1749,17)+.14*Damp(t-.164,995,9)+.22*edge*ramp*Math.Exp(-t*4);
            // Mechanism wind-up and spring slip, ending in slowing ticks.
            default:
                if(warning)return (.37*band+.24*Tone(217,t))*Math.Pow(.5+.5*Sweep(11,28,len,t,1),7)*ramp+.13*Sweep(505,704,len,t,1.7)*ramp;
                if(strike)return .40*Damp(t,319,19)+.26*Sweep(508,177,len,t,.75)*Math.Exp(-t*12)+.21*edge*(Pulse(t,.02,.023,61)+Pulse(t,.071,.02,59)+Pulse(t,.15,.019,53));
                return .45*Damp(t,240,11)+.24*Damp(t-.09,501,21)+.15*Damp(t-.235,408,27)+.14*Damp(t-.445,277,25)+.11*band*ramp;
        }
    }

    static void WriteWav(string target,int foe,int action,double len) {
        int count=(int)Math.Round(len*Rate);
        var samples=new double[count];
        var rng=new Random(13815+foe*983+action*53);
        double slow=0,fast=0,sum=0;
        for(int i=0;i<count;i++) {
            double t=(double)i/Rate,n=rng.NextDouble()*2-1;
            slow+=.032*(n-slow);fast+=.31*(n-fast);
            samples[i]=Math.Tanh(Sample(foe,action,t,len,slow,fast-slow,n-fast)*1.35);
            sum+=samples[i];
        }
        double mean=sum/count,peak=0;
        for(int i=0;i<count;i++) {
            double a=Math.Min(1,i/(.008*Rate)),b=Math.Min(1,(count-1-i)/(.046*Rate));
            samples[i]=(samples[i]-mean)*(.5-.5*Math.Cos(Math.PI*a))*(.5-.5*Math.Cos(Math.PI*b));
            peak=Math.Max(peak,Math.Abs(samples[i]));
        }
        double targetPeak=action==0?.42:action==1?.59:.48;
        using(var file=File.Create(target))
        using(var writer=new BinaryWriter(file)) {
            writer.Write(Encoding.ASCII.GetBytes("RIFF"));writer.Write(36+count*2);
            writer.Write(Encoding.ASCII.GetBytes("WAVEfmt "));writer.Write(16);writer.Write((short)1);
            writer.Write((short)1);writer.Write(Rate);writer.Write(Rate*2);writer.Write((short)2);writer.Write((short)16);
            writer.Write(Encoding.ASCII.GetBytes("data"));writer.Write(count*2);
            double multiplier=targetPeak*32767/peak;
            foreach(double sample in samples)writer.Write((short)Math.Round(sample*multiplier));
        }
    }

    public static void Render(string path) {
        Directory.CreateDirectory(path);
        string folderMeta=path+".meta";
        if(!File.Exists(folderMeta))File.WriteAllText(folderMeta,"fileFormatVersion: 2\nguid: "+StableId("EnemySound")+"\nfolderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n");
        for(int foe=0;foe<Names.Length;foe++)for(int action=0;action<Actions.Length;action++){
            string key=Names[foe]+"-"+Actions[action],target=Path.Combine(path,key+".wav");
            WriteWav(target,foe,action,Lengths[foe,action]);
            if(File.Exists(target+".meta"))continue;
            File.WriteAllText(target+".meta","fileFormatVersion: 2\nguid: "+StableId(key)+
                "\nAudioImporter:\n  externalObjects: {}\n  serializedVersion: 8\n  defaultSettings:\n    serializedVersion: 2\n    loadType: 0\n    sampleRateSetting: 0\n    sampleRateOverride: 44100\n    compressionFormat: 0\n    quality: 1\n    conversionMode: 0\n    preloadAudioData: 1\n  platformSettingOverrides: {}\n  forceToMono: 0\n  normalize: 0\n  loadInBackground: 0\n  ambisonic: 0\n  3D: 1\n  userData: Original synthesized Childhood II enemy cue\n  assetBundleName:\n  assetBundleVariant:\n");
        }
    }
}
'@
[ChildhoodIIEnemyCueSynthesis]::Render($out)
