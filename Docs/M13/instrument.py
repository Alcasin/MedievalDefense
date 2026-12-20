"""Install temporary probes only in a disposable, preference-isolated copy of e50cc3f.
Run from repository root after baseline suites. Never point this at the live project.
"""
from pathlib import Path
import re

base = Path('Library/M13Audit')
if base.resolve() != Path.cwd()/'Library'/'M13Audit' or 'companyName: M13AuditIsolated' not in (base/'ProjectSettings/ProjectSettings.asset').read_text():
    raise RuntimeError('Requires a standalone copy with the audit company name')
src = base/'Assets/_Project/Scripts'
tests = base/'Assets/_Project/Tests/PlayMode'
here = Path(__file__).parent
probes = {
    'Application/LevelSession': 'AdvanceFrame FixedTick OnEnemyRemoved',
    'Application/WaveScheduler': 'Tick',
    'Application/EnemySession': 'Spawn Tick EvaluateSupport Resolve',
    'Application/CombatSession': 'Tick DamageArea Chain TickInferno ApplyDamage',
    'Domain/EnemyRuntime': 'Tick Heal',
    'Domain/ProjectileRuntime': 'Tick',
    'Domain/EnemyQueries': 'InRadius AlongSegment Nearest',
    'Domain/FirstTargeting': 'Select',
    'Presentation/M3GameController': 'SimulateFrame SyncViews Refresh RefreshShopCards OnEnemySpawned OnEnemyRemoved OnProjectileLaunched OnProjectileRemoved OnChainJumped OnAreaTriggered',
    'Presentation/M3GameController.Feedback': 'AnimateFeedback Credit RetireEnemy',
    'Presentation/GameAudio': 'Play MixEffects',
    'Presentation/BattleAudioBridge': 'Update',
}
labels = []
# Read clean inputs for repeatable instrumentation. Output is always in the audit copy.
for file, methods in probes.items():
    target = src/(file+'.cs')
    code = target.relative_to(base).read_text(encoding='utf-8-sig')
    for method in methods.split():
        pattern = r'(?m)^        (?:private|public|internal) (?:static )?\w+ '+method+r'\([^{};]*?\)\s*\{'
        label = file.split('/')[-1]+'.'+method
        code, count = re.subn(pattern, lambda m:m.group()+'\n            using var auditTimer = new MedievalDefense.Domain.AuditScope('+str(len(labels))+');',code,count=1)
        if count != 1: raise ValueError(label)
        labels.append(label)
    if file=='Presentation/M3GameController.Feedback':
        code=code[:code.rfind('    }')]+"""
        public (int events,int dead,int gold,int idleImpacts,int idleShots,int idleEnemies) AuditViews()
        {
            int dead=0,gold=0,idle=0;
            foreach(var echo in echoes) if(echo!=null && echo.Duration>0) dead++;
            foreach(var reward in rewards) if(reward!=null && reward.Label.gameObject.activeSelf) gold++;
            foreach(var stack in enemyViewPools.Values) idle+=stack.Count;
            return (timedVisuals.Count,dead,gold,freeImpactViews.Count,freeProjectileViews.Count,idle);
        }
    }
}
"""
    target.write_text(code,encoding='utf-8')
(src/'Domain/AuditScope.cs').write_text("""
using System;
using System.Diagnostics;
namespace MedievalDefense.Domain
{
    public readonly struct AuditScope : IDisposable
    {
        public static readonly string[] Names = { LABELS };
        public static long[] Calls = new long[Names.Length], Time = new long[Names.Length], Bytes = new long[Names.Length];
        public static bool Enabled;
        readonly int id;
        readonly long started, allocated;
        public AuditScope(int index)
        {
            id = Enabled ? index : -1;
            started = Enabled ? Stopwatch.GetTimestamp() : 0;
            allocated = Enabled ? GC.GetAllocatedBytesForCurrentThread() : 0;
        }
        public void Dispose()
        {
            if (id < 0) return;
            Bytes[id] += GC.GetAllocatedBytesForCurrentThread()-allocated;
            Time[id] += Stopwatch.GetTimestamp()-started;
            Calls[id]++;
        }
        public static void Reset()
        {
            Array.Clear(Calls,0,Calls.Length);
            Array.Clear(Time,0,Time.Length);
            Array.Clear(Bytes,0,Bytes.Length);
        }
    }
}
""".replace('LABELS',', '.join('"'+s+'"' for s in labels)),encoding='utf-8')
campaign = tests/'CampaignPlayModeTests.cs'
original = campaign.relative_to(base).read_text(encoding='utf-8-sig')
stress = (tests/'TowerUpgradesPlayModeTests.cs').read_text(encoding='utf-8-sig')
stress = stress.split('TwoHundredEnemyFiftyTowerThreeSpeedStressResetsCleanly()')[1].split('yield return Load();')[1].split('int peakEnemies')[0]
runner = (here/'Audit.cs.txt').read_text().replace('STRESS_SETUP',stress)
runner += '\n'+(here/'Verify.cs.txt').read_text()
campaign.write_text(original[:original.rfind('    }')]+runner+'\n    }\n}\n',encoding='utf-8')
