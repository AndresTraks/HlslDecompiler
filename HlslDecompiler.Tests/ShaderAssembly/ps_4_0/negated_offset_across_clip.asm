ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input_ps linear v1
dcl_output o0
dcl_temps 4
mov r0.xy, -cb0[0].xy
sample r1, v0.xyxx, t0, s0
mad r0.x, r1.w, v1.w, r0.x
lt r0.x, r0.x, l(0)
discard_nz r0.x
mov r0.z, l(0)
add r0.xy, r0.yz, v0.xy
sample r0, r0.xyxx, t0, s0
mad r0.x, -r1.w, v1.w, r0.w
mov r2.xw, cb0[0].yz
mov r2.yz, l(0, 0, 0, 0)
add r3, r2, v0.xyxy
add r0.yz, -r2.zw, v0.xy
sample r2, r0.yzyy, t0, s0
mad r0.y, -r1.w, v1.w, r2.w
sample r2, r3.xyxx, t0, s0
sample r3, r3.zwzz, t0, s0
mad r0.z, -r1.w, v1.w, r3.w
mad r0.w, -r1.w, v1.w, r2.w
mul r1, r1, v1
add r0.x, |r0.x|, |r0.w|
add r0.x, |r0.z|, r0.x
add r0.x, |r0.y|, r0.x
min r0.x, r0.x, l(1)
add r0.x, -r0.x, l(1)
mul o0.xyz, r0.xxx, r1.xyz
mov o0.w, r1.w
ret
