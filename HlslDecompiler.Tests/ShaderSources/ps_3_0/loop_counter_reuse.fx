float4 k;

float4 main(float4 texcoord : TEXCOORD) : COLOR
{
	float t0 = 1 / (k.y - k.x);
	float4 t1 = 0;
	[loop]
	for (int i = 0; i < 3; i++) {
		float4 t3 = sign(texcoord - i) * smoothstep(0, 1, t0 * (i * texcoord - k.x)) + t1;
		t1 = k.z >= fmod(t3.x, k.w) ? t3 : clamp(t3, -k, k);
	}
	return t1;
}
