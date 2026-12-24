cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_typed_texture2d (float,float,float,float) u0
dcl_input vThreadID.xy
dcl_temps 8
dcl_thread_group 8, 8, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0, r0, t0
ineg r1.x, cb0[0].x
mov r2.zw, l(0, 0, 0, 0)
mov r3, l(0, 0, 0, 0)
mov r1.y, l(0)
mov r4.y, r1.x
loop
ilt r1.z, cb0[0].x, r4.y
breakc_nz r1.z
imul null, r1.z, r4.y, -r4.y
mov r5, r3
mov r1.w, r1.y
mov r4.x, r1.x
loop
ilt r4.z, cb0[0].x, r4.x
breakc_nz r4.z
iadd r2.xy, r4.xy, vThreadID.xy
ld_indexable(texture2d)(float,float,float,float) r6, r2, t0
add r7, -r0, r6
dp4 r2.x, r7, r7
mul r2.x, r2.x, l(-14.4269505)
exp r2.x, r2.x
imad r2.y, -r4.x, r4.x, r1.z
itof r2.y, r2.y
mul r2.y, r2.y, l(0.144269511)
exp r2.y, r2.y
mul r4.z, r2.y, r2.x
mad r5, r6, r4.z, r5
mad r1.w, r2.x, r2.y, r1.w
iadd r4.x, r4.x, l(1)
endloop
mov r3, r5
mov r1.y, r1.w
iadd r4.y, r4.y, l(1)
endloop
div r0, r3, r1.y
store_uav_typed u0, vThreadID.xyyy, r0
ret
