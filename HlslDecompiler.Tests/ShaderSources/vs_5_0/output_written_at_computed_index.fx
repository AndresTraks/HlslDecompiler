float4 values[4];

void main(uint index : INDEX, out float value[4] : VALUE, out float4 sv_position : SV_Position)
{
	value[0] = 0;
	value[1] = 1;
	value[2] = 2;
	value[3] = 3;
	value[index] = values[1].x;
	sv_position = values[0];
}
