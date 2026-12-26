bool skin : register(b0);
float4 bones[60];
float4x4 wvp;

struct VS_IN
{
	float4 position : POSITION;
	float4 blendweight : BLENDWEIGHT;
	float4 blendindices : BLENDINDICES;
	float4 color : COLOR;
};

struct VS_OUT
{
	float4 position : POSITION;
	float4 color : COLOR;
};

VS_OUT main(VS_IN i)
{
	VS_OUT o;

	float4 r0;
	int a0;
	float4 r1;
	float3 r2;
	if (skin) {
		r0.x = (-abs(i.blendweight.x) >= abs(i.blendweight.x)) ? 1 : 0;
		if (-abs(i.blendweight.x) >= abs(i.blendweight.x)) {
			r0.y = 3 * i.blendindices.x;
			r0.z = frac(r0.y);
			r0.w = r0.y + -r0.z;
			r0.y = (r0.y < -r0.y) ? 1 : 0;
			r0.z = (-r0.z < r0.z) ? 1 : 0;
			r0.y = r0.y * r0.z + r0.w;
			a0 = r0.y;
			r1.x = dot(i.position, bones[a0]);
			r1.y = dot(i.position, bones[a0 + 1]);
			r1.z = dot(i.position, bones[a0 + 2]);
			r1.xyz = r1.xyz * i.blendweight.xxx;
			r0.y = 1;
		} else {
			if (-abs(i.blendweight.x) >= abs(i.blendweight.x)) {
				r1.xyz = 0;
				r0.z = 1;
			} else {
				r0.z = (-abs(i.blendweight.y) >= abs(i.blendweight.y)) ? 1 : 0;
				if (-abs(i.blendweight.y) >= abs(i.blendweight.y)) {
					r1.xyz = 0;
				} else {
					r0.w = 3 * i.blendindices.y;
					r2.x = frac(r0.w);
					r2.y = r0.w + -r2.x;
					r0.w = (r0.w < -r0.w) ? 1 : 0;
					r2.x = (-r2.x < r2.x) ? 1 : 0;
					r0.w = r0.w * r2.x + r2.y;
					a0 = r0.w;
					r2.x = dot(i.position, bones[a0]);
					r2.y = dot(i.position, bones[a0 + 1]);
					r2.z = dot(i.position, bones[a0 + 2]);
					r1.xyz = r2.xyz * i.blendweight.yyy;
				}
			}
			r0.x = r0.x + r0.z;
			r0.y = (-r0.x < r0.x) ? 1 : 0;
		}
		if (r0.y != -r0.y) {
			r0.x = 1;
		} else {
			r0.x = (-abs(i.blendweight.z) >= abs(i.blendweight.z)) ? 1 : 0;
			if (-abs(i.blendweight.z) >= abs(i.blendweight.z)) {
			} else {
				r0.y = 3 * i.blendindices.z;
				r0.z = frac(r0.y);
				r0.w = r0.y + -r0.z;
				r0.y = (r0.y < -r0.y) ? 1 : 0;
				r0.z = (-r0.z < r0.z) ? 1 : 0;
				r0.y = r0.y * r0.z + r0.w;
				a0 = r0.y;
				r2.x = dot(i.position, bones[a0]);
				r2.y = dot(i.position, bones[a0 + 1]);
				r2.z = dot(i.position, bones[a0 + 2]);
				r1.xyz = i.blendweight.zzz * r2.xyz + r1.xyz;
			}
		}
		if (r0.x != -r0.x) {
		} else {
			if (-abs(i.blendweight.w) >= abs(i.blendweight.w)) {
			} else {
				r0.x = 3 * i.blendindices.w;
				r0.y = frac(r0.x);
				r0.z = r0.x + -r0.y;
				r0.x = (r0.x < -r0.x) ? 1 : 0;
				r0.y = (-r0.y < r0.y) ? 1 : 0;
				r0.x = r0.x * r0.y + r0.z;
				a0 = r0.x;
				r0.x = dot(i.position, bones[a0]);
				r0.y = dot(i.position, bones[a0 + 1]);
				r0.z = dot(i.position, bones[a0 + 2]);
				r1.xyz = i.blendweight.www * r0.xyz + r1.xyz;
			}
		}
		r1.w = 1;
	} else {
		r1 = i.position;
	}
	o.position.x = dot(r1, transpose(wvp)[0]);
	o.position.y = dot(r1, transpose(wvp)[1]);
	o.position.z = dot(r1, transpose(wvp)[2]);
	o.position.w = dot(r1, transpose(wvp)[3]);
	o.color = i.color;

	return o;
}
