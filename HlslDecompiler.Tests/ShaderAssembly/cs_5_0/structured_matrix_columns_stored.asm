cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[3], immediateIndexed
dcl_uav_structured u0, 28
dcl_input vThreadID.x
dcl_temps 2
dcl_thread_group 4, 1, 1
utof r0.x, vThreadID.x
mul r1.xy, r0.xx, cb0[0].xy
mul r1.zw, r0.xx, cb0[1].xy
mul r0.xy, r0.xx, cb0[2].xy
store_structured u0, vThreadID.x, l(0), r1
store_structured u0.xy, vThreadID.xx, l(16), r0.xy
iadd r0.x, vThreadID.x, l(4)
store_structured u0.x, r0.x, l(12), cb0[2].x
store_structured u0.x, vThreadID.x, l(24), l(2)
ret
