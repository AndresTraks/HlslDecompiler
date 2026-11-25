cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_temps 2
dcl_thread_group 64, 1, 1
udiv r0.x, r1.x, vThreadIDInGroupFlattened.x, l(3)
imul null, r0.y, r1.x, l(3)
imad r0.x, r0.x, l(16), r0.y
store_structured u0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
ret
