'use strict';
// Player body tracks only. Native hit effects, strands, summoned objects and
// projectiles have separate renderers. Do not redirect those to a body.
const assert=require('node:assert/strict');
const poses={
  SilkRush:['Silk Charge Antic','Silk Charge','Silk Charge Recover',
            'Silk Charge Antic Zap','Silk Charge Zap','Silk Charge Recover Zap'],
  Storm:['AirSphere Antic','AirSphere RepeatAntic','AirSphere Attack','AirSphere End'],
  SilkBurst:['Silk Bomb Antic','Silk Bomb Antic Q','Silk Bomb Loop','Silk Bomb Recover'],
  Volley:['Silk Boss Needle Cast'],
  Salute:['Taunt','Taunt Rings','Taunt Idle','Taunt End to Idle','Taunt Back','Taunt Back Up',
          'Taunt Straight Back','Taunt Straight Back Q','Taunt Back End',
          'Taunt Collapse1','Taunt Collapse2','Taunt CollapseHit','Dress Flourish'],
  CounterLesson:['Get Parry Prepare','Get Parry Dash','Get Parry End'],
  Ascent:['Super Jump Antic','Super Jump Throw','Super Jump Throw Wait','Super Jump Jump Antic',
          'Super Jump Loop','Super Jump Hit Roof','Super Jump Hit Roof Q','Super Jump Fall',
          'Super Jump Antic Cancel','Super Jump Catch Cancel','Super Jump Loop Cancel'],
  Hang:['Ring Grab Hornet','Ring Grab Rail','Ring Drop Impact','Ring Eject','Ring Turn',
        'Ring Look Up','Ring Look Up End','Ring Look Down','Ring Look Down End'],
  Evade:['Scuttle Start','Scuttle TurnToLoop','Scuttle Loop','Scuttle End','Scuttle Vault',
         'Scuttle Fall','Scuttle Jump','Scuttle Climb','Scuttle Climb End','Shuttlecock Antic','Shuttlecock'],
  Struggle:['Grab Escape','Weakened Stun End','Weak Flinch To Idle','Weak TryAttack',
            'Weak TryJumpAntic','Weak Rise To Idle','Weak Fall','Weak Idle Look Up','Weak Walk',
            'Weak Walk Faster','Weak Walk To Idle','Run To Walk Weak','Idle To Run Weak','Idle Slap'],
  Rally:['Challenge Strong','TurnToChallengeStrong','ChallengeStrongToIdle','Challenge Talk Start',
         'Challenge Talk','Challenge Talk Idle','Challenge Talk End','Challenge Talk Idle Start',
         'Challenge Talk End ToIdle','Challenge Talk End ToTalk','TurnToChallengeTalk',
         'ToChallengeTalk','TurnToChallengeIdle','Kneel To Challenge Idle','Thwip To Idle'],
  Launch:['Fast Travel Leap','Hop To Somersault','Somersault Pin Drop'],
  Hurl:['ToolThrow M','ToolThrow Q','ToolThrowAlt Q'],
  Brew:['Charge Up','Charge Up Air'],
  Overload:['Blue Health Over Burst','Collect Silk Heart']
};
const extensions={
  Bind:['Bind First','BindBurst First','Bind First End','Bind First Stand','Bind Cursed Start',
        'Bind Cursed Mid','Bind Cursed End','BindCharge Witch','BindCharge Witch Long','BindCharge Witch Quick']
};
const tools={
  Injector:/^(?:Poison )?Syringe (?:Antic|Hit|End)$/,
  Screw:/^Screw Attack (?:Start|Loop|End)$/,
  Flint:/^Flint Strike (?:Air|Ground) Pt[12]$/,
  Cannon:/^Rosary Cannon /,
  Siphon:/^Extractor /,
  Web:/^WebShot (?:Antic(?: W)?|Fire)$/,
  Rod:/^Lightning Rod Throw(?: Q)?$/,
  Trap:/^Snare Set /,
  Line:/^Linecaster /
};
const states=[...Object.keys(poses),'Heart',...Object.keys(tools)];
const routes=new Map();
for(const [kind,list] of Object.entries({...poses,...extensions}))for(const n of list){
 assert(!routes.has(n),n);routes.set(n,kind);
}
const bare=n=>routes.has(n)||/^Bind(?:Charge|Burst|Cancel) (?:Ground|Air)$/.test(n);
function toolKind(n){
 const k=Object.keys(tools).filter(key=>tools[key].test(n));
 assert.equal(k.length,1,n);return k[0];
}
module.exports={states,routes,bare,toolKind};
