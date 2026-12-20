float4 k;
sampler2D s0;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	half4 t0 = 0;
	for (float t1 = 0; t1 < 4; t1 = t1 + 1) {
		float4 t2 = tex2D(s0, t1 * k.xy + texcoord);
		t0 = t0 + t2 * k.z;
	}
	return t0;
}
