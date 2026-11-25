hs_5_0
hs_decls
dcl_input_control_point_count 4
dcl_output_control_point_count 4
dcl_tessellator_domain domain_quad
dcl_tessellator_partitioning partitioning_integer
dcl_tessellator_output_primitive output_triangle_cw
dcl_globalFlags refactoringAllowed
dcl_constantbuffer CB0[1], immediateIndexed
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
dcl_output_siv o0.x, finalQuadUeq0EdgeTessFactor
dcl_output_siv o1.x, finalQuadVeq0EdgeTessFactor
dcl_output_siv o2.x, finalQuadUeq1EdgeTessFactor
dcl_output_siv o3.x, finalQuadVeq1EdgeTessFactor
dcl_temps 1
dcl_indexrange o0 4
mov r0.x, vForkInstanceID.x
mov o[r0.x].x, cb0[0].x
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
hs_fork_phase
dcl_hs_fork_phase_instance_count 4
dcl_input vForkInstanceID
dcl_input vicp[4][0].x
dcl_input vicp[4][1].x
dcl_input vicp[4][2].x
dcl_output o6.x
dcl_output o7.x
dcl_output o8.x
dcl_output o9.x
dcl_temps 1
dcl_indexrange o6 4
dcl_indexrange vicp[4][0] 3
ult r0.x, vForkInstanceID.x, l(2)
and r0.x, r0.x, l(1)
and r0.y, vForkInstanceID.x, l(1)
mov r0.z, vForkInstanceID.x
mov o[r0.z + 6].x, vicp[r0.y][r0.x + 1].x
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 4
dcl_input vForkInstanceID
dcl_input vicp[4][0].y
dcl_input vicp[4][1].y
dcl_input vicp[4][2].y
dcl_output o6.y
dcl_output o7.y
dcl_output o8.y
dcl_output o9.y
dcl_temps 1
dcl_indexrange o6 4
dcl_indexrange vicp[4][0] 3
ult r0.x, vForkInstanceID.x, l(2)
and r0.x, r0.x, l(1)
and r0.y, vForkInstanceID.x, l(1)
mov r0.z, vForkInstanceID.x
mov o[r0.z + 6].y, vicp[r0.y][r0.x + 1].y
ret
hs_fork_phase
dcl_hs_fork_phase_instance_count 4
dcl_input vForkInstanceID
dcl_input vicp[4][0].z
dcl_input vicp[4][1].z
dcl_input vicp[4][2].z
dcl_output o6.z
dcl_output o7.z
dcl_output o8.z
dcl_output o9.z
dcl_temps 1
dcl_indexrange o6 4
dcl_indexrange vicp[4][0] 3
ult r0.x, vForkInstanceID.x, l(2)
and r0.x, r0.x, l(1)
and r0.y, vForkInstanceID.x, l(1)
mov r0.z, vForkInstanceID.x
mov o[r0.z + 6].z, vicp[r0.y][r0.x + 1].z
ret
