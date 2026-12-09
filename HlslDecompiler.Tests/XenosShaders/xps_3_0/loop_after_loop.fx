float4 k;
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float t0 = abs(texcoord.x) >= 0 ? 0 : 1;
	[loop]
	for (int i = 0; i < 16; i++) {
		t0 = t0 + k.x;
	}
	float2 t1 = texcoord;
	[loop]
	for (int j = 0; j < 4; j++) {
		t0 = t0 + tex2D(s, t1).x;
		t1 = t0 * -k.yx + texcoord;
	}
	return tex2D(s, t1);
}
