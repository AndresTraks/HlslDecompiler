cs_5_0
dcl_globalFlags refactoringAllowed
dcl_uav_structured u0, 16
dcl_uav_structured u1, 12
dcl_input vThreadID.xy
dcl_temps 1
dcl_thread_group 8, 1, 1
store_structured u0.xyz, vThreadID.xxx, l(0), l(1, 2, 3, 0)
utof r0.xy, vThreadID.xy
mul r0.xy, r0.xy, l(0.5, 0.5, 0, 0)
store_structured u1.xy, vThreadID.xx, l(4), r0.xy
ret
