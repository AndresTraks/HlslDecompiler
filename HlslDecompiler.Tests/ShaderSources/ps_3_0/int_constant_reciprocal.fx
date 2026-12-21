float4 step : register(c0);
int count;
sampler2D t : register(s0);

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = 0;
	for (int i = 0; i < count; i++) {
		t0 += tex2Dlod(t, float4((float)i * step.xy + texcoord, 0, 0));
	}
	return t0 / count;
}
