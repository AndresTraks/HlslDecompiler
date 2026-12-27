ps_4_0
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2darray (float,float,float,float) t0
dcl_input_ps linear v1.xyz
dcl_output o0
dcl_temps 3
add r0.x, cb0[0].x, l(-1)
max r0.y, v1.z, l(0)
min r0.x, r0.x, r0.y
round_ni r1.x, r0.x
add r0.x, r0.x, -r1.x
add r1.w, r1.x, l(1)
mov r1.yz, v1.xy
sample r2, r1.yzwy, t0, s0
sample r1, r1.yzxy, t0, s0
add r2, -r1, r2
mad o0, r0.x, r2, r1
ret
