float4 gParam : register(c0);
sampler2D s0;

float4 main(float4 texcoord : TEXCOORD) : POSITION
{
	float4 o;

	float4 r0;
	float4 r1;
	r0.xy = frac(gParam.yx);
	r0.xy = -r0.xy + gParam.yx;
	if (-abs(r0.y) >= abs(r0.y)) {
		r1 = tex2Dlod(s0, texcoord);
		o.yz = r1.xy;
	} else {
		o.yz = texcoord.yx;
	}
	r0.y = frac(texcoord.x);
	r0.y = -r0.y + texcoord.x;
	r0.xy = (-abs(r0.xy) >= abs(r0.xy)) ? 1 : 0;
	r0.zw = -texcoord.wx + texcoord.zw;
	o.x = r0.y * r0.z + texcoord.w;
	o.w = r0.x * r0.w + texcoord.x;

	return o;
}
