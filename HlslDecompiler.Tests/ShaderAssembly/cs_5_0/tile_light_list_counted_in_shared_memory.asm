cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[5], immediateIndexed
dcl_resource_structured t0, 16
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadGroupID.xy
dcl_temps 2
dcl_tgsm_raw g0, 4
dcl_tgsm_structured g1, 4, 32
dcl_thread_group 64, 1, 1
if_z vThreadIDInGroupFlattened.x
store_raw g0.x, l(0), l(0)
endif
sync_g_t
mov r0.x, vThreadIDInGroupFlattened.x
loop
uge r0.y, r0.x, cb0[0].x
breakc_nz r0.y
ld_structured_indexable(structured_buffer, stride=16)(mixed,mixed,mixed,mixed) r1, r0.x, l(0), t0
dp3 r0.y, cb0[1].xyz, r1.xyz
add r0.y, r0.y, cb0[1].w
dp3 r0.z, cb0[2].xyz, r1.xyz
add r0.z, r0.z, cb0[2].w
lt r0.yz, -r1.ww, r0.yz
and r0.y, r0.z, r0.y
dp3 r0.z, cb0[3].xyz, r1.xyz
add r0.z, r0.z, cb0[3].w
lt r0.z, -r1.w, r0.z
and r0.y, r0.z, r0.y
dp3 r0.z, cb0[4].xyz, r1.xyz
add r0.z, r0.z, cb0[4].w
lt r0.z, -r1.w, r0.z
and r0.y, r0.z, r0.y
if_nz r0.y
imm_atomic_iadd r1.x, g0, l(0), l(1)
ult r0.y, r1.x, l(32)
if_nz r0.y
store_structured g1.x, r1.x, l(0), r0.x
endif
endif
iadd r0.x, r0.x, l(64)
endloop
sync_g_t
imad r0.x, vThreadGroupID.y, cb0[0].y, vThreadGroupID.x
ld_raw r0.y, l(0), g0.x
umin r0.y, r0.y, l(32)
if_z vThreadIDInGroupFlattened.x
imul null, r0.z, r0.x, l(33)
store_structured u0.x, r0.z, l(0), r0.y
endif
ult r0.y, vThreadIDInGroupFlattened.x, r0.y
if_nz r0.y
imad r0.x, r0.x, l(33), vThreadIDInGroupFlattened.x
iadd r0.x, r0.x, l(1)
ld_structured r0.y, vThreadIDInGroupFlattened.x, l(0), g1.x
store_structured u0.x, r0.x, l(0), r0.y
endif
ret
