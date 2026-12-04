float4 values[4];

void main(uint index : INDEX, out float value[4] : VALUE, out float4 sv_position : SV_Position)
{
	int r0;
	value[0] = 0;
	value[1] = 1;
	value[2] = 2;
	value[3] = 3;
	r0 = index;
	value[r0.x] = values[1].x;
	sv_position = values[0];
}
