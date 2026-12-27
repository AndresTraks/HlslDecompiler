float4 palette[4];
uint stride;

float4 main(float2 texcoord : TEXCOORD) : SV_Target
{
	float4 t0 = 0;
	[loop]
	for (uint t1 = 0; t1 < 4; t1++) {
		t0 += palette[(t1 * stride) & 3] * (texcoord.x + (float)t1);
	}
	return t0 + (float)((asuint(texcoord.y) >> 23) & 255);
}
