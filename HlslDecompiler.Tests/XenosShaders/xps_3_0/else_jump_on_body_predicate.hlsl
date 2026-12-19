float4 offset;
float4 velocity;
sampler2D s;

float4 main(float2 texcoord : TEXCOORD) : COLOR
{
	float4 t1 = tex2D(s, texcoord);
	float3 t0 = -texcoord.x >= 0 ? t1.zyx : tex2D(s, texcoord.yx).zyx;
	float t2 = -texcoord.x >= 0 ? t1.w : 1;
	float t3 = t2;
	[branch]
	if (t3 >= 0) {
		t2 = t0.y + velocity.x >= 0 ? t0.y + velocity.x : velocity.x + 1 + t0.y;
		t0.xy = t0.zx + velocity.yz >= 0 ? t0.zx + velocity.yz : velocity.yz + 1 + t0.zx;
		t0.z = t0.x - offset.y >= 0 ? t0.x - offset.y : t0.x + 1 - offset.y;
	} else {
		if (t3 < 0) {
			t0 = 0;
			t2 = 0;
		}
	}
	return float4(t2, t0);
}
