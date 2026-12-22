float2 texel;
int taps;
sampler2D tex;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = -taps;
	float4 t1 = 0;
	float t2 = 0;
	while (taps >= t0) {
		float t3 = exp(0.100000001 * (t0 * -t0));
		t1 += tex2Dlod(tex, float4(t0 * texel + texcoord, 0, 0)) * t3;
		t2 += t3;
		t0++;
	}
	return t1 / t2;
}
