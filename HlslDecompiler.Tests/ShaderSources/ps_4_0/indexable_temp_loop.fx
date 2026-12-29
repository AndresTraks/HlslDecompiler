float4 offsets[4];
uint count;

float4 main(float4 texcoord : TEXCOORD) : SV_Target
{
	float4 x0[4];

	x0[0] = texcoord;
	x0[1] = texcoord.yzwx + offsets[1];
	x0[2] = texcoord * offsets[2];
	x0[3] = offsets[3] - texcoord;
	float4 t0 = 0;
	for (uint i = 0; i < count; i++) {
		t0 += x0[i & 3];
	}
	return t0;
}
