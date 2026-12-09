float4 offset;
float4 velocity;
sampler2D s;

float4 main(float2 uv : TEXCOORD) : COLOR
{
	float4 p = tex2D(s, uv);
	if (uv.x > 0) {
		p = float4(tex2D(s, uv.yx).xyz, 1);
	}
	[branch] if (p.w >= 0) {
		p.xyz = p.xyz + velocity.yxz >= 0 ? p.xyz + velocity.yxz : p.xyz + velocity.yxz + 1;
		float3 d = p.zyx - offset.zxy;
		float3 e = d.zyx >= 0 ? d.zyx : p.xyz + 1 - offset.yxz;
		p.w = e.x;
	} else {
		p = 0;
	}
	return p.yxzw;
}
