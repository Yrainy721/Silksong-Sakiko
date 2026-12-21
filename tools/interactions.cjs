'use strict';
// Exact names from the player library. Keep visual effects, menu sprites and
// bench variants out of the standing and moving interaction handlers.
const groups = {
  Chart: ['Map Open','Map Idle','Map Walk','Map Turn','Map Away'],
  Door: ['Enter','Exit','Exit Door To Idle','Exit To Idle','TurnToBG','TurnFromBG',
         'Idle BG','TurnToFG','TurnToBG Loop','TurnFromBG Loop'],
  Talk: ['Talking Standard','Turn Head Backward','Idle Backward','Talking Backward',
         'Turn Head Forward','Look Up Talk','Look Down Talk','Look Up Half',
         'Look Up Half Talk','Look Up Half End','Look Up Half End ToIdle'],
  Collect: ['Collect Normal 1','Collect Normal 2','Collect Normal 3',
            'Collect Normal 1 Q','Collect Normal 3 Q','Collect Stand 1',
            'Collect Stand 2','Collect Stand 3'],
  ThrowHigh: ['ToolThrow Up'],
  ThrowWall: ['ToolThrow Wall'],
  Craft: ['Quick Craft Ground','Quick Craft Air']
};
const routes = new Map(Object.entries(groups).flatMap(([key,names])=>names.map(n=>[n,key])));
module.exports={groups,routes};
