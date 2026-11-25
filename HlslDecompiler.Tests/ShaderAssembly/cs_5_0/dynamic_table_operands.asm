cs_5_0
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 0.000000, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0.000000, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0.000000, 0, 0, 0 }, { 0.000000, 0, 0, 0 }, { 0, 0, 0, 0 }, { 0.000000, 0, 0, 0 } }
dcl_resource_structured t0, 4
dcl_uav_structured u0, 4
dcl_input vThreadIDInGroupFlattened
dcl_temps 1
dcl_thread_group 8, 1, 1
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.x, vThreadIDInGroupFlattened.x, l(0), t0.x
and r0.x, r0.x, l(7)
iadd r0.y, vThreadIDInGroupFlattened.x, l(8)
ld_structured_indexable(structured_buffer, stride=4)(mixed,mixed,mixed,mixed) r0.z, r0.y, l(0), t0.x
imul null, r0.w, r0.z, icb[r0.x].x
store_structured u0.x, vThreadIDInGroupFlattened.x, l(0), r0.w
iadd r0.w, r0.x, l(1)
and r0.w, r0.w, l(7)
if_nz icb[r0.w].x
imad r0.x, r0.z, icb[r0.x].x, l(5)
store_structured u0.x, r0.y, l(0), r0.x
endif
ret
