float4 k;
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t0 = float4(k.z, -k.yx * k.z + texcoord, 0.0625);
	[loop]
	for (int i = 0; i < 4; i++) {
		float t1 = t0.w;
		t0.w = 0.5 * t0.w;
		t0.x = ((0 < 1 - t0.x - tex2D(s, t0.yz).x) ? 1 : 0) * t1 + t0.x - t0.w;
		t0.yz = t0.x * -k.yx + texcoord;
	}
	return t0.yzxw;
}
