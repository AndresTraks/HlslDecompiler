cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[2], immediateIndexed
dcl_uav_structured u0, 32
dcl_input vThreadID.x
dcl_temps 1
dcl_thread_group 64, 1, 1
store_structured u0.x, vThreadID.x, l(12), cb0[0].w
iadd r0.xy, vThreadID.xx, l(1, 2, 0, 0)
store_structured u0.xyz, r0.xxx, l(20), cb0[1].yzw
store_structured u0, r0.y, l(16), cb0[1]
ret
