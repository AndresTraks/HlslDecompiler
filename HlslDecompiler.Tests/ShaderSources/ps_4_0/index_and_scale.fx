float4 palette[4];
uint stride;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[loop]
	for (uint i = 0; i < 4; i++) {
		t0 += palette[(i * stride) & 3] * (texcoord.x + (float)i);
	}
	return t0 + (float)((asuint(texcoord.y) >> 23) & 255);
}
