cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 4
dcl_input vThreadID.xy
dcl_temps 1
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x
add r0.x, r0.x, -cb0[0].x
lt r0.y, r0.x, l(1)
eq r0.z, r0.x, l(0)
mul r0.x, r0.x, l(0.25)
movc r0.y, r0.y, r0.z, l(0.5)
and r0.x, r0.y, r0.x
add r0.x, r0.y, r0.x
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
