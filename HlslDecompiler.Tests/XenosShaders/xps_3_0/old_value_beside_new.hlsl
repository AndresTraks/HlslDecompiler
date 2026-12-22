float4 k;
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = 0.0625;
	float t1 = k.z;
	float2 t2 = -k.yx * k.z + texcoord;
	[loop]
	for (int i = 0; i < 4; i++) {
		float t3 = t0;
		t0 *= 0.5;
		t1 = ((0 < 1 - t1 - tex2D(s, t2).x) ? 1 : 0) * t3 + t1 - t0;
		t2 = t1 * -k.yx + texcoord;
	}
	return float4(t2, t1, t0);
}
