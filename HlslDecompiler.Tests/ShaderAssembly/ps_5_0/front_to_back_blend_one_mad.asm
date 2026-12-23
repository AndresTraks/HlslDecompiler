ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2d (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_output o0
dcl_temps 3
mov r0, l(0, 0, 0, 0)
mov r1.x, l(0)
loop
ige r1.y, r1.x, cb0[0].x
breakc_nz r1.y
itof r1.y, r1.x
mad r1.yz, cb0[0].zw, r1.yy, v0.xy
sample_l_indexable(texture2d)(float,float,float,float) r2, r1.yzyy, t0, s0, l(0)
lt r1.y, r2.w, l(0.00999999978)
if_nz r1.y
iadd r1.y, r1.x, l(1)
mov r1.x, r1.y
continue
endif
add r1.y, -r0.w, l(1)
mad r2, r2, r1.y, r0
lt r1.y, cb0[0].y, r2.w
if_nz r1.y
mov r0, r2
break
endif
mov r0, r2
iadd r1.x, r1.x, l(1)
endloop
mov o0, r0
ret
