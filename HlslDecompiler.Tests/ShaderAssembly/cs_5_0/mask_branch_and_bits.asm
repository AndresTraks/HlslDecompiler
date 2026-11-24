cs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 1.5, 0, 0, 0 }, { 2, 0, 0, 0 }, { 4, 0, 0, 0 }, { 8, 0, 0, 0 }, { 12, 0, 0, 0 } }
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 4
dcl_input vThreadID.xy
dcl_temps 3
dcl_thread_group 8, 8, 1
mov r0.y, l(0)
mov r1.zw, l(0, 0, 0, 0)
mov r2.xyz, l(1102315520, 0, 0, 0)
loop
uge r0.z, r2.z, l(5)
breakc_nz r0.z
mov r0.x, r2.z
iadd r1.xy, r0.xy, vThreadID.xy
ld_indexable(texture2d)(float,float,float,float) r0.x, r1.x, t0.x
add r0.x, r0.x, -cb0[0].x
lt r0.z, r2.x, |r0.x|
lt r0.w, icb[r2.z].x, r2.x
and r0.z, r0.w, r0.z
if_nz r0.z
lt r0.z, l(0), r0.x
lt r0.x, r0.x, l(0)
iadd r0.x, -r0.z, r0.x
itof r0.x, r0.x
eq r2.y, r0.x, cb0[0].x
mov r2.x, icb[r2.z].x
endif
iadd r2.z, r2.z, l(1)
endloop
mul r0.x, r2.x, l(0.5)
and r0.x, r2.y, r0.x
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
