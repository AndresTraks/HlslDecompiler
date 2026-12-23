ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 2
dcl_indexableTemp x0[8], 4
sample_l_indexable(texture2d)(float,float,float,float) r0.x, v0.x, t0.x, s0, l(0)
mov x0[0].x, r0.x
add r0, v0.xyxy, l(0.00999999978, 0, 0.0199999996, 0)
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, l(0)
mov x0[1].x, r0.x
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.z, t0.x, s0, l(0)
mov x0[2].x, r0.x
add r0, v0.xyxy, l(0.0299999993, 0, 0.0399999991, 0)
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, l(0)
mov x0[3].x, r0.x
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.z, t0.x, s0, l(0)
mov x0[4].x, r0.x
add r0, v0.xyxy, l(0.0499999970, 0, 0.0599999987, 0)
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, l(0)
mov x0[5].x, r0.x
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.z, t0.x, s0, l(0)
mov x0[6].x, r0.x
add r0.xy, v0.xy, l(0.0700000003, 0, 0, 0)
sample_l_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x, s0, l(0)
mov x0[7].x, r0.x
mov r0.x, l(1)
loop
ige r0.z, r0.x, l(8)
breakc_nz r0.z
mov r0.z, x0[r0.x].x
iadd r0.xy, r0.xx, l(1, -1, 0, 0)
mov r1.x, r0.y
loop
ige r0.w, r1.x, l(0)
mov r1.z, x0[r1.x].x
lt r1.w, r0.z, r1.z
and r0.w, r0.w, r1.w
breakc_z r0.w
iadd r1.xy, r1.xx, l(-1, 1, 0, 0)
mov x0[r1.y].x, r1.z
endloop
iadd r0.y, r1.x, l(1)
mov x0[r0.y].x, r0.z
endloop
mov o0.x, x0[3].x
mov o0.y, x0[4].x
and r0.x, cb0[0].x, l(7)
mov o0.z, x0[r0.x].x
mov r0.x, x0[0].x
mov r0.y, x0[7].x
add r0.x, r0.y, r0.x
mul o0.w, r0.x, l(0.5)
ret
