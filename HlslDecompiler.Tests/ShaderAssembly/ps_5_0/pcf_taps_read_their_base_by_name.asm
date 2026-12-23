ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_sampler s0, mode_comparison
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xyz
dcl_output o0.x
dcl_temps 3
mov r0.xyz, v0.xyz
mov r0.w, l(1)
dp4 r1.x, r0, cb0[0]
dp4 r1.y, r0, cb0[1]
dp4 r1.z, r0, cb0[2]
dp4 r0.x, r0, cb0[3]
div r0.xyz, r1.xyz, r0.xxx
mul r1.xy, r0.xy, l(0.5, -0.5, 0, 0)
mad r1.zw, r0.xy, l(0, 0, 0.5, -0.5), l(0, 0, 0.5, 0.5)
mov r2.xw, cb0[4].yz
mov r2.yz, l(0, 0.5, 0.5, 0)
add r1, r1.zyxw, r2
add r0.z, r0.z, -cb0[4].x
mad r0.xy, r0.xy, l(0.5, -0.5, 0, 0), l(0.5, 0.5, 0, 0)
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.w, r1.x, t0.x, s0, r0.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.x, r1.z, t0.x, s0, r0.z
sample_c_lz_indexable(texture2d)(float,float,float,float) r1.y, r0.y, t0.x, s0, r0.z
add r0.xy, r0.xy, cb0[4].yz
sample_c_lz_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, r0.z
add r0.y, r0.w, r1.y
add r0.y, r1.x, r0.y
add r0.x, r0.x, r0.y
mul o0.x, r0.x, l(0.25)
ret
