cs_5_0
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
dcl_resource_texture2d (float,float,float,float) t0
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_input vThreadID.xy
dcl_temps 2
dcl_tgsm_structured g0, 4, 64
dcl_tgsm_structured g1, 4, 64
dcl_thread_group 64, 1, 1
mov r0.xy, vThreadID.xy
mov r0.zw, l(0, 0, 0, 0)
ld_indexable(texture2d)(float,float,float,float) r0.x, r0.x, t0.x
store_structured g0.x, vThreadIDInGroupFlattened.x, l(0), r0.x
min r0.x, r0.x, cb0[0].x
not r0.x, r0.x
store_structured g1.x, vThreadIDInGroupFlattened.x, l(0), r0.x
sync_g_t
xor r0.x, vThreadIDInGroupFlattened.x, l(1)
ld_structured r0.y, r0.x, l(0), g0.x
sync_g_t
mov r1.x, vThreadIDInGroupFlattened.x
mov r1.y, l(0)
atomic_umax g0, r1.xyxx, r0.y
sync_g_t
ld_structured r0.x, r0.x, l(0), g1.x
not r0.x, r0.x
add_sat r0.x, r0.x, l(-0.00100000005)
f32tof16 r0.x, r0.x
ld_structured r0.y, vThreadIDInGroupFlattened.x, l(0), g0.x
f32tof16 r0.y, r0.y
imad r0.x, r0.y, l(65536), r0.x
store_structured u0.x, vThreadID.x, l(0), r0.x
ret
