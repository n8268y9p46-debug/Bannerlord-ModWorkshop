using System;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Runtime.Serialization;
using System.Collections.Generic;

class IntegrationChecks
{
    const BindingFlags All = BindingFlags.Public | BindingFlags.NonPublic | BindingFlags.Instance | BindingFlags.Static;
    static readonly List<string> roots = new List<string>();
    static int count;
    static void Check(string name, bool condition)
    {
        if (!condition) throw new Exception(name);
        Console.WriteLine("PASS " + name);
        count++;
    }
    static object Shell(Type type)
    {
        var value = FormatterServices.GetUninitializedObject(type);
        GC.SuppressFinalize(value);
        return value;
    }
    static void Main(string[] args)
    {
        var game = args[0];
        var output = args[1];
        var bin = @"bin\Win64_Shipping_Client";
        roots.Add(Path.Combine(game,bin));
        foreach(var name in new[]{"Native","SandBox","StoryMode","Bannerlord.Harmony","Bannerlord.ButterLib","Bannerlord.UIExtenderEx","Bannerlord.MBOptionScreen"})
            roots.Add(Path.Combine(game,"Modules",name,bin));
        AppDomain.CurrentDomain.AssemblyResolve += (s,e) => {
            var name = new AssemblyName(e.Name).Name + ".dll";
            foreach (var dir in roots) {
                var path = Path.Combine(dir,name);
                if (File.Exists(path)) return Assembly.LoadFrom(path);
            }
            return null;
        };
        var bandits = Assembly.LoadFrom(Path.Combine(output,"BanditIntegration",bin,"BanditSiege.dll"));
        var reserved = bandits.GetType("Bandit_Black_Hole.BanditRules",true).GetMethod("IsReserved",All);
        object[] basic={true,false,false,false,false,"bandit_1",null,false,false};
        Check("free roaming party eligible",!(bool)reserved.Invoke(null,basic));
        object[] reservedValues={false,true,true,true,true,"custom_bandit_warlord_1","custom_bandit_warlord_2",true,true};
        string[] cases={"inactive","in battle","besieging","army","attached","warlord","following warlord","locked target","marching to siege"};
        for(int i=0;i<basic.Length;i++){
            var row=(object[])basic.Clone(); row[i]=reservedValues[i];
            Check(cases[i],(bool)reserved.Invoke(null,row));
        }
        var duels=Assembly.LoadFrom(Path.Combine(output,"DuelIntegration",bin,"MissionDuel.dll"));
        var mb=Assembly.Load("TaleWorlds.MountAndBlade");
        var rules=duels.GetType("MolochsDuels.DuelRules",true);
        var mission=Shell(mb.GetType("TaleWorlds.MountAndBlade.Mission",true));
        var fieldMission=Shell(mission.GetType());
        rules.GetMethod("MarkCampaignMission",All).Invoke(null,new[]{mission});
        var owns=rules.GetMethod("IsCampaignMission",All);
        Check("campaign mission exclusively owned",(bool)owns.Invoke(null,new[]{mission}));
        Check("another mission remains field-owned",!(bool)owns.Invoke(null,new[]{fieldMission}));
        var controller=duels.GetType("MolochsDuels.DuelMissionController",true);
        var agentType=mb.GetType("TaleWorlds.MountAndBlade.Agent",true);
        var player=Shell(agentType); var enemy=Shell(agentType); var spectator=Shell(agentType);
        var removed=controller.GetMethod("OnAgentRemoved",All);
        foreach(var first in new[]{player,enemy}){
            var c=Shell(controller);
            controller.GetField("_playerAgent",All).SetValue(c,player);
            controller.GetField("_duelAgent",All).SetValue(c,enemy);
            Action<object> remove=agent=>removed.Invoke(c,new object[]{agent,null,null,null});
            Func<string,bool> flag=n=>(bool)controller.GetField(n,All).GetValue(c);
            remove(spectator);
            Check("spectator does not decide result",!flag("_duelHasEnded"));
            remove(first);
            Check("participant decides result",flag("_duelHasEnded") && flag("_duelWon")==ReferenceEquals(first,enemy));
            remove(first==player?enemy:player);
            Check("later removal cannot reverse result",flag("_duelWon")==ReferenceEquals(first,enemy));
            object[] leaveArgs={false};
            Check("completed duel can exit",controller.GetMethod("OnEndMissionRequest",All).Invoke(c,leaveArgs)==null && (bool)leaveArgs[0]);
        }
        var cleanup=duels.GetType("MolochsDuels.FieldDuelCleanup",true);
        var end=cleanup.GetMethod("OnEndMission",All);
        end.Invoke(Shell(cleanup),null);
        Check("retreat before a duel needs no native cache",true);
        var cache=new System.Collections.Hashtable { {12,"old formation"} };
        cleanup.GetMethod("Bind",All).Invoke(null,new object[]{cache});
        end.Invoke(Shell(cleanup),null);
        Check("retreat clears initialized formation cache",cache.Count==0);
        Console.WriteLine(count+" checks passed");
    }
}



