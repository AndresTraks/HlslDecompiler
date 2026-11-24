cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 4
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
mov r0.y, l(0)
mov r1.zw, l(0, 0, 0, 0)
mov r0.xzw, l(1, 0, 1102315520, 0)
loop
uge r2.x, r0.x, l(6)
breakc_nz r2.x
iadd r1.xy, r0.xy, vThreadID.xy
ld_indexable(texture2d)(float,float,float,float) r1.x, r1.x, t0.x
add r1.x, r1.x, -cb0[0].x
mov r2.x, |r1.x|
lt r1.y, r0.z, r2.x
lt r2.y, l(0), r1.x
movc r0.zw, r1.yy, r2.xy, r0.zw
iadd r0.x, r0.x, l(1)
endloop
mul r0.x, r0.z, l(0.5)
and r0.x, r0.w, r0.x
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
