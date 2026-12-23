ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[4], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
sample_indexable(texture2d)(float,float,float,float) r0.xyz, v0.xyx, t0.xyz, s0
mul r0.xyz, r0.xyz, cb0[0].xxx
mad r1.xyz, r0.xyz, l(2.50999999, 2.50999999, 2.50999999, 0), l(0.0299999993, 0.0299999993, 0.0299999993, 0)
mul r1.xyz, r0.xyz, r1.xyz
mad r2.xyz, r0.xyz, l(2.43000007, 2.43000007, 2.43000007, 0), l(0.589999974, 0.589999974, 0.589999974, 0)
mad r0.xyz, r0.xyz, r2.xyz, l(0.140000001, 0.140000001, 0.140000001, 0)
div_sat r0.xyz, r1.xyz, r0.xyz
mad r1.xy, cb0[0].yy, l(2.50999999, 2.43000007, 0, 0), l(0.0299999993, 0.589999974, 0, 0)
mul r0.w, r1.x, cb0[0].y
mad r1.x, cb0[0].y, r1.y, l(0.140000001)
div_sat r0.w, r0.w, r1.x
div r0.xyz, r0.xyz, r0.www
add r1.xyz, -r0.xyz, l(1, 1, 1, 0)
mul r1.xyz, r1.xyz, cb0[1].xyz
mad r0.xyz, r0.xyz, cb0[3].xyz, r1.xyz
max r0.xyz, r0.xyz, l(0, 0, 0, 0)
log r0.xyz, r0.xyz
div r1.xyz, l(1, 1, 1, 1), cb0[2].xyz
mul r0.xyz, r0.xyz, r1.xyz
exp r0.xyz, r0.xyz
dp3 o0.w, r0.xyz, l(0.212599993, 0.715200007, 0.0722000003, 0)
mov o0.xyz, r0.xyz
ret
