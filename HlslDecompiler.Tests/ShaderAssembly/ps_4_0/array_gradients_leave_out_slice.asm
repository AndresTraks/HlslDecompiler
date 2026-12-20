ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2darray (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 3
round_ni r0.x, v1.z
max r0.x, r0.x, l(0)
add r0.y, cb0[0].z, l(-1)
min r0.z, r0.y, r0.x
frc r1.xy, v1.xy
mul r0.xy, r1.xy, cb0[0].xy
deriv_rtx r1.xyz, v1.xyx
mul r1.xyz, r1.xyz, cb0[0].xyx
deriv_rty r2.xyz, v1.xyx
mul r2.xyz, r2.xyz, cb0[0].xyx
sample_d o0, r0.xyzx, t0, s0, r1.xyzx, r2.xyzx
ret
