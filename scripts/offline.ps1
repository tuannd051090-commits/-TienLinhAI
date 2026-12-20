$ErrorActionPreference='Stop'
Set-Location "$PSScriptRoot/.."
$fx="$env:windir\Microsoft.NET\Framework64\v4.0.30319"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.dll"
Add-Type -Path "$PSHOME/Microsoft.CodeAnalysis.CSharp.dll"
$refs=[Microsoft.CodeAnalysis.MetadataReference[]] @(
foreach($dll in 'mscorlib','System','System.Core','System.Drawing','System.Windows.Forms','System.Xaml','System.Xml','System.Web.Extensions','System.Web','System.Data','WPF/PresentationFramework','WPF/PresentationCore','WPF/WindowsBase','WPF/UIAutomationClient','WPF/UIAutomationTypes'){
[Microsoft.CodeAnalysis.MetadataReference]::CreateFromFile("$fx/$dll.dll")
})
$trees=[Microsoft.CodeAnalysis.SyntaxTree[]] @(
foreach($file in Get-ChildItem src/Core/*.cs,src/Desktop/*.cs,scripts/Legacy.cs,scripts/Check.cs){
$s=Get-Content $file -Raw
$s=$s.Replace('Environment.TickCount64','Compat.GetTickCount64()').Replace('Math.Clamp','Compat.Clamp').Replace('ArgumentOutOfRangeException.ThrowIfNegative(ms);','if(ms<0)throw new ArgumentOutOfRangeException();').Replace('Enum.GetValues<Pose>()','Enum.GetValues(typeof(Pose))')
$s=$s.Replace('using Microsoft.Extensions.DependencyInjection;','') -replace '(?s)using var services=.*?GetRequiredService<Pet>\(\);','using var storage=new Store(Path.Combine(Folder,"pet.db"));var pet=new Pet(storage);'
[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($s,$null,$file.Name)
}
$xaml=(Get-Content src/Desktop/Fairy.xaml -Raw).Replace(' x:Class="TienLinh.Fairy"','')
$fields=''; $init=''
foreach($m in [regex]::Matches($xaml,'<(\w+) [^>]*?x:Name="(\w+)"')){
$n=$m.Groups[2].Value
$t=if($m.Groups[1].Value -eq 'Path'){'System.Windows.Shapes.Path'}else{'System.Windows.Controls.Canvas'}
$fields+="$t $n;"
$init+="$n=($t)root.FindName(`"$n`");"
}
$code='namespace TienLinh{public partial class Fairy{'+$fields+'void InitializeComponent(){var root=(System.Windows.Controls.UserControl)System.Windows.Markup.XamlReader.Parse(@"'+$xaml.Replace('"','""')+'");Content=root;Resources=root.Resources;'+$init+'}}}'
[Microsoft.CodeAnalysis.CSharp.CSharpSyntaxTree]::ParseText($code)
)
$resources=[Microsoft.CodeAnalysis.ResourceDescription[]] @(
[Microsoft.CodeAnalysis.ResourceDescription]::new('manifest.json',[Func[IO.Stream]]{[IO.File]::OpenRead("$PWD/assets/characters/thanh-y/manifest.json")},$true)
[Microsoft.CodeAnalysis.ResourceDescription]::new('realms.json',[Func[IO.Stream]]{[IO.File]::OpenRead("$PWD/config/realms.json")},$true)
)
$options=[Microsoft.CodeAnalysis.CSharp.CSharpCompilationOptions]::new([Microsoft.CodeAnalysis.OutputKind]::WindowsApplication).WithMainTypeName("TienLinh.Program").WithPlatform([Microsoft.CodeAnalysis.Platform]::X64)
$comp=[Microsoft.CodeAnalysis.CSharp.CSharpCompilation]::Create("TienLinhAI",$trees,$refs,$options)
New-Item -ItemType Directory -Force dist | Out-Null
$mem=[IO.MemoryStream]::new()
$result=$comp.Emit($mem,$null,$null,$null,$resources)
if(!$result.Success){$result.Diagnostics | Where-Object Severity -eq Error | ForEach-Object ToString;throw 'Build failed'}
[IO.File]::WriteAllBytes("$PWD/dist/TienLinhAI.exe",$mem.ToArray())
"Built dist/TienLinhAI.exe"

$tester=$comp.WithOptions($options.WithMainTypeName("TienLinh.CheckRunner").WithOutputKind([Microsoft.CodeAnalysis.OutputKind]::ConsoleApplication))
$buffer=[IO.MemoryStream]::new()
$testBuild=$tester.Emit($buffer,$null,$null,$null,$resources)
if(!$testBuild.Success){throw "Test compilation failed"}
[IO.File]::WriteAllBytes("$PWD/dist/Checks.exe",$buffer.ToArray())
& ./dist/Checks.exe
if($LASTEXITCODE){throw 'Tests failed'}
