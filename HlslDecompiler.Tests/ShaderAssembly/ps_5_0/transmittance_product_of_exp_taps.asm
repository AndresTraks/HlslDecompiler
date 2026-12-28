ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
add r0.xy, v0.xy, cb0[0].xy
sample_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0
mul r0.x, -r0.x, cb0[0].z
mul r0.x, r0.x, l(1.44269502)
exp r0.x, r0.x
sample_indexable(texture2d)(float,float,float,float) r0.y, v0.y, t0.x, s0
mul r0.y, -r0.y, cb0[0].z
mul r0.y, r0.y, l(1.44269502)
exp r0.y, r0.y
mul r0.x, r0.x, r0.y
mad r0.yz, cb0[0].xy, l(0, 2, 2, 0), v0.xy
sample_indexable(texture2d)(float,float,float,float) r0.y, r0.z, t0.x, s0
mul r0.y, -r0.y, cb0[0].z
mul r0.y, r0.y, l(1.44269502)
exp r0.y, r0.y
mul r0.x, r0.y, r0.x
mad r1, cb0[0].xyxy, l(3, 3, 4, 4), v0.xyxy
sample_indexable(texture2d)(float,float,float,float) r0.y, r1.y, t0.x, s0
sample_indexable(texture2d)(float,float,float,float) r0.z, r1.z, t0.x, s0
mul r0.yz, -r0.yz, cb0[0].zz
mul r0.yz, r0.yz, l(0, 1.44269502, 1.44269502, 0)
exp r0.z, r0.z
exp r0.y, r0.y
mul r0.x, r0.y, r0.x
mul r0.x, r0.z, r0.x
mad r0.yz, cb0[0].xy, l(0, 5, 5, 0), v0.xy
sample_indexable(texture2d)(float,float,float,float) r0.y, r0.z, t0.x, s0
mul r0.y, -r0.y, cb0[0].z
mul r0.y, r0.y, l(1.44269502)
exp r0.y, r0.y
mul o0, r0.y, r0.x
ret
