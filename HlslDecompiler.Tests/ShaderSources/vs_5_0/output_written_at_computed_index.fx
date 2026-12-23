float4 values[4];

void main(uint index : INDEX, out float value[4] : VALUE, out float4 sv_position : SV_Position)
{
	[unroll]
	for (int k = 0; k <= 3; k++) {
		value[k] = k;
	}
	value[index] = values[1].x;
	sv_position = values[0];
}
