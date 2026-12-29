ps_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_sampler s0, mode_default
dcl_resource_texture2darray (float,float,float,float) t0
dcl_input_ps linear v0.xy
dcl_input vCoverage
dcl_output o0
dcl_temps 3
mov r0.xy, v0.xy
mov r1, l(0, 0, 0, 0)
mov r0.w, l(0)
loop
uge r2.x, r0.w, cb0[0].x
breakc_nz r2.x
utof r0.z, r0.w
sample_l_indexable(texture2darray)(float,float,float,float) r2, r0.xyzx, t0, s0, l(0)
eq r0.z, r2.w, l(0)
if_nz r0.z
iadd r0.z, r0.w, l(1)
mov r0.w, r0.z
continue
endif
add r0.z, -r1.w, l(1)
mad r2, r2, r0.z, r1
lt r0.z, l(0.990000010), r2.w
if_nz r0.z
mov r1, r2
break
endif
mov r1, r2
iadd r0.w, r0.w, l(1)
endloop
lt r0.x, r1.w, l(0.00999999978)
ieq r0.y, vCoverage.x, l(0)
or r0.x, r0.y, r0.x
discard_nz r0.x
mov o0, r1
ret
