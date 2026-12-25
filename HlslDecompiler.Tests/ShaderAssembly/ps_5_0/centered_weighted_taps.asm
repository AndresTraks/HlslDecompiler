ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[8], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
mul r0.xz, cb0[0].xx, l(-3, 0, -2, 0)
mov r0.yw, l(0, 0, 0, 0)
add r0, r0, v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r1, r0.zwzz, t0, s0
sample_indexable(texture2d)(float,float,float,float) r0, r0.xyxx, t0, s0
mul r1, r1, cb0[2].x
mad r0, r0, cb0[1].x, r1
mov r1.x, -cb0[0].x
mov r1.yw, l(0, 0, 0, 0)
add r1.xy, r1.xy, v0.xy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
mad r0, r2, cb0[3].x, r0
sample_indexable(texture2d)(float,float,float,float) r2, v0.xyxx, t0, s0
mad r0, r2, cb0[4].x, r0
mov r1.z, cb0[0].x
add r1.xy, r1.zw, v0.xy
sample_indexable(texture2d)(float,float,float,float) r1, r1.xyxx, t0, s0
mad r0, r1, cb0[5].x, r0
mul r1.xz, cb0[0].xx, l(2, 0, 3, 0)
mov r1.yw, l(0, 0, 0, 0)
add r1, r1, v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r2, r1.xyxx, t0, s0
sample_indexable(texture2d)(float,float,float,float) r1, r1.zwzz, t0, s0
mad r0, r2, cb0[6].x, r0
mad o0, r1, cb0[7].x, r0
ret
