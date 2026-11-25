hs_5_0
hs_decls
dcl_input_control_point_count 4
dcl_output_control_point_count 4
dcl_tessellator_domain domain_quad
dcl_tessellator_partitioning partitioning_integer
dcl_tessellator_output_primitive output_triangle_cw
dcl_globalFlags refactoringAllowed
dcl_immediateConstantBuffer { { 0.000000, 0, 0.000000, 0.000000 }, { 0, 0.000000, 0.000000, 0 }, { 0.000000, 0.000000, 0, 0.000000 }, { 0.000000, 0.000000, 0.000000, 0.000000 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0, 0, 0, 0 }, { 0.000000, 0.000000, 0.000000, 0 }, { 0, 0, 0.000000, 0 } }
dcl_constantbuffer CB0[15], dynamicIndexed
hs_control_point_phase
dcl_input vOutputControlPointID
dcl_input v[4][0].xyz
dcl_output o0.xyz
dcl_temps 1
mov r0.x, vOutputControlPointID
add o0.xyz, v[r0.x][0].xyz, v[r0.x][0].xyz
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 4
dcl_input vForkInstanceID
dcl_input vicp[4][0].xyz
dcl_output_siv o0.x, finalQuadUeq0EdgeTessFactor
dcl_output_siv o1.x, finalQuadVeq0EdgeTessFactor
dcl_output_siv o2.x, finalQuadUeq1EdgeTessFactor
dcl_output_siv o3.x, finalQuadVeq1EdgeTessFactor
dcl_temps 2
dcl_indexrange o0 4
ineg r0.x, vForkInstanceID.x
mov r0.y, vForkInstanceID.x
mov r0.z, icb[r0.y + 4].z
mov r0.w, icb[r0.y].w
mad r0.z, vicp[r0.z][0].x, cb0[r0.w + 1].x, cb0[0].x
mov r1.xy, icb[r0.y + 3].xy
mad r0.z, vicp[r1.y][0].y, cb0[r1.x + 5].x, r0.z
mad r0.x, vicp[r0.x + 3][0].z, cb0[r0.w + 3].x, r0.z
mov r0.z, icb[r0.y].y
add r0.x, r0.x, vicp[r0.z][0].x
udiv null, r0.z, vForkInstanceID.x, l(3)
ult r0.w, vForkInstanceID.x, l(1)
movc r0.z, r0.w, l(1), r0.z
mov r0.w, icb[r0.y].z
mad r0.x, vicp[r0.z][0].y, cb0[r0.w + 6].x, r0.x
mov r0.w, icb[r0.y].x
mad r0.x, vicp[r0.z + 1][0].z, cb0[r0.w + 3].x, r0.x
mov o[r0.y].x, r0.x
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 2
dcl_input vForkInstanceID
dcl_output_siv o4.x, finalQuadUInsideTessFactor
dcl_output_siv o5.x, finalQuadVInsideTessFactor
dcl_temps 1
dcl_indexrange o4 2
mov r0.x, vForkInstanceID.x
mov o[r0.x + 4].x, cb0[0].x
ret
