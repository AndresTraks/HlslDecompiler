ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 7
gather4_indexable(texture2d)(float,float,float,float) r0, v0.xyxx, t0.wxyz, s0.x
mov r1.x, r0.y
gather4_indexable(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0.y
mov r1.y, r2.x
gather4_indexable(texture2d)(float,float,float,float) r3, v0.xyxx, t0, s0.z
mov r1.z, r3.x
mov r4.x, r0.z
mov r4.y, r2.y
mov r4.z, r3.y
min r5.xyz, r1.xyz, r4.xyz
max r1.xyz, r1.xyz, r4.xyz
mov r4.x, r0.w
mov r4.y, r2.z
mov r4.z, r3.z
dp4 r6.x, r0.yzwx, l(0.25, 0.25, 0.25, 0.25)
mov r0.y, r2.w
dp4 r6.y, r2, l(0.25, 0.25, 0.25, 0.25)
mov r0.z, r3.w
dp4 r6.z, r3, l(0.25, 0.25, 0.25, 0.25)
min r2.xyz, r0.xyz, r4.xyz
max r0.xyz, r0.xyz, r4.xyz
max r0.xyz, r0.xyz, r1.xyz
min r1.xyz, r2.xyz, r5.xyz
sample_indexable(texture2d)(float,float,float,float) r2.xyz, v0.xyx, t0.xyz, s0
add r3.xyz, -r6.xyz, r2.xyz
mad r2.xyz, r3.xyz, cb0[0].zzz, r2.xyz
max r1.xyz, r1.xyz, r2.xyz
min o0.xyz, r0.xyz, r1.xyz
mov o0.w, l(1)
ret
