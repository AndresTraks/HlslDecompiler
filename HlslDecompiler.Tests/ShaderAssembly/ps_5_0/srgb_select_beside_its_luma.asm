ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v1.xy
dcl_output o0
dcl_temps 3
sample_indexable(texture2d)(float,float,float,float) r0.xyz, v1.xyx, t0.xyz, s0
mul r0.xyz, r0.xyz, cb0[0].xxx
mad r1.xyz, r0.xyz, l(2.50999999, 2.50999999, 2.50999999, 0), l(0.0299999993, 0.0299999993, 0.0299999993, 0)
mul r1.xyz, r0.xyz, r1.xyz
mad r2.xyz, r0.xyz, l(2.43000007, 2.43000007, 2.43000007, 0), l(0.589999974, 0.589999974, 0.589999974, 0)
mad r0.xyz, r0.xyz, r2.xyz, l(0.140000001, 0.140000001, 0.140000001, 0)
div_sat r0.xyz, r1.xyz, r0.xyz
log r1.xyz, r0.xyz
mul r1.xyz, r1.xyz, l(0.416666657, 0.416666657, 0.416666657, 0)
exp r1.xyz, r1.xyz
mad r1.xyz, r1.xyz, l(1.05499995, 1.05499995, 1.05499995, 0), l(-0.0549999997, -0.0549999997, -0.0549999997, 0)
ge r2.xyz, l(0.00313080009, 0.00313080009, 0.00313080009, 0), r0.xyz
mul r0.xyz, r0.xyz, l(12.9200001, 12.9200001, 12.9200001, 0)
movc r0.xyz, r2.xyz, r0.xyz, r1.xyz
dp3 o0.w, r0.xyz, l(0.298999995, 0.587000012, 0.114000000, 0)
mov o0.xyz, r0.xyz
ret
