float4 gParam : register(c0);
sampler2D s0;

float4 main(float4 texcoord : TEXCOORD) : POSITION
{
	float t0 = floor(gParam.y);
	float2 t1;
	if (floor(gParam.x) == 0) {
		t1 = tex2Dlod(s0, texcoord).xy;
	} else {
		t1 = texcoord.yx;
	}
	return float4(lerp(texcoord.w, texcoord.z, floor(texcoord.x) == 0 ? 1.0 : 0.0), t1, lerp(texcoord.x, texcoord.w, t0 == 0 ? 1.0 : 0.0));
}
