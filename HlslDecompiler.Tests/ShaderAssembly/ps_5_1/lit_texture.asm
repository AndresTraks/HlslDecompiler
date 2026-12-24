ps_5_1
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 2
sample r0, v0.xyxx, t0, s0
dp3 r1.x, v1.xyz, v1.xyz
rsq r1.x, r1.x
mul r1.xyz, r1.xxx, v1.xyz
dp3_sat r1.x, r1.xyz, -cb0[0].xyz
add r1.x, r1.x, cb0[0].w
mul o0.xyz, r0.xyz, r1.xxx
mov o0.w, r0.w
ret
