# Swarm cluster setup — Ubuntu Server, 5 nodes

Builds the 5-node Swarm cluster (3 managers + 2 workers) that
`docker-stack.swarm.yml` deploys onto. Harbor (`192.168.10.143:80`) is
already up and separate from this cluster. Run the commands in each phase
on every node of the type indicated, substituting real hostnames/IPs for
the placeholders.

Suggested naming / specs (from the infra-prerequisites note in
`docker-stack.swarm.yml`):

| Node       | Role    | vCPU | RAM  |
|------------|---------|------|------|
| swarm-mgr1 | manager | 2    | 4GB  |
| swarm-mgr2 | manager | 2    | 4GB  |
| swarm-mgr3 | manager | 2    | 4GB  |
| swarm-wrk1 | worker  | 12   | 20GB |
| swarm-wrk2 | worker  | 12   | 20GB |

Anti-affinity reminder (from earlier design): spread the 3 managers across
3 different physical hosts, and the 2 workers across 2 different physical
hosts from each other — configure this at the hypervisor level (VMware DRS
VM-VM anti-affinity rule, or Hyper-V `AntiAffinityClassNames`) when you
create the VMs; nothing below does this for you.

---

## Phase 0 — provision the 5 VMs

Create 5 Ubuntu Server 22.04 or 24.04 VMs with the specs above. Minimal
install is fine (no desktop environment, OpenSSH server enabled). Give
each a static IP and a hostname matching the table above (or your own
naming — just stay consistent through the rest of this doc).

Fill in the real IPs here for your own reference as you go:

```
swarm-mgr1 = <MGR1_IP>
swarm-mgr2 = <MGR2_IP>
swarm-mgr3 = <MGR3_IP>
swarm-wrk1 = <WRK1_IP>
swarm-wrk2 = <WRK2_IP>
harbor     = 192.168.10.143
```

---

## Phase 1 — on EVERY node (all 5): install Docker Engine

```bash
sudo apt-get update
sudo apt-get install -y ca-certificates curl gnupg

sudo install -m 0755 -d /etc/apt/keyrings
curl -fsSL https://download.docker.com/linux/ubuntu/gpg | sudo gpg --dearmor -o /etc/apt/keyrings/docker.gpg
sudo chmod a+r /etc/apt/keyrings/docker.gpg

echo \
  "deb [arch=$(dpkg --print-architecture) signed-by=/etc/apt/keyrings/docker.gpg] https://download.docker.com/linux/ubuntu \
  $(. /etc/os-release && echo "$VERSION_CODENAME") stable" | \
  sudo tee /etc/apt/sources.list.d/docker.list > /dev/null

sudo apt-get update
sudo apt-get install -y docker-ce docker-ce-cli containerd.io docker-buildx-plugin docker-compose-plugin

# (optional) run docker without sudo
sudo usermod -aG docker $USER
# log out/in (or `newgrp docker`) for that to take effect
```

Verify: `docker --version` and `sudo systemctl status docker` (should be
`active (running)`).

---

## Phase 2 — on EVERY node (all 5): trust Harbor as an insecure (HTTP) registry

Harbor is running HTTP-only on port 80, not HTTPS — every node that will
pull images (which, with `node.role == worker` constraints, is really just
the 2 workers, but do it on all 5 for consistency and in case a manager
ever needs to pull) needs to be told this registry is trusted without TLS:

```bash
sudo mkdir -p /etc/docker
sudo tee /etc/docker/daemon.json > /dev/null <<'EOF'
{
  "insecure-registries": ["192.168.10.143:80"]
}
EOF
sudo systemctl restart docker
```

Verify: `sudo docker pull 192.168.10.143:80/aspireecheck/scheduler:latest`
should succeed on each node (delete the pulled image afterward if you
don't want it sitting there yet: `docker rmi 192.168.10.143:80/aspireecheck/scheduler:latest`).

---

## Phase 3 — on EVERY node (all 5): open the required firewall ports

Only needed between the 5 Swarm nodes themselves (not to the outside
world). If using `ufw`:

```bash
# Repeat --from for every OTHER node's IP (both managers and workers)
sudo ufw allow from <OTHER_NODE_IP> to any port 2377 proto tcp   # cluster management
sudo ufw allow from <OTHER_NODE_IP> to any port 7946 proto tcp   # gossip
sudo ufw allow from <OTHER_NODE_IP> to any port 7946 proto udp   # gossip
sudo ufw allow from <OTHER_NODE_IP> to any port 4789 proto udp   # overlay data (VXLAN)
```

Also allow each node to reach Harbor on 192.168.10.143:80 (outbound,
usually unrestricted by default, but check if you have egress rules).

---

## Phase 4 — on swarm-mgr1 ONLY: initialize the swarm

```bash
sudo docker swarm init --advertise-addr <MGR1_IP>
```

This prints two `docker swarm join ...` commands — one with a manager
token, one with a worker token. Copy both; you'll need them in the next
two phases. (If you lose them: `docker swarm join-token manager` /
`docker swarm join-token worker` from swarm-mgr1 reprints them.)

---

## Phase 5 — on swarm-mgr2 and swarm-mgr3: join as managers

```bash
sudo docker swarm join --token <MANAGER_TOKEN> <MGR1_IP>:2377
```

---

## Phase 6 — on swarm-wrk1 and swarm-wrk2: join as workers

```bash
sudo docker swarm join --token <WORKER_TOKEN> <MGR1_IP>:2377
```

---

## Phase 7 — verify, from any manager

```bash
sudo docker node ls
```

Expect 5 rows: 3 with `Manager Status` = `Reachable` or `Leader`, 2 with
it blank (workers). All should show `Status: Ready`.

---

## Phase 8 — get the stack files onto a manager

From your dev machine, copy `docker-stack.swarm.yml` and `.env` (both in
`AspireECheck.AppHost/aspire-output/`) to swarm-mgr1, e.g.:

```powershell
scp "AspireECheck.AppHost\aspire-output\docker-stack.swarm.yml" user@<MGR1_IP>:~/
scp "AspireECheck.AppHost\aspire-output\.env" user@<MGR1_IP>:~/
```

**Not covered here on purpose:** the actual `docker stack deploy` step.
That deserves its own pass (confirming `.env` values resolve correctly on
swarm-mgr1, checking `docker config`/secret handling for `CACHE_PASSWORD`
and `INTERNAL_SCHEDULER_SECRET` rather than leaving them in a plaintext
`.env` on the server, and a dry run before the real cutover) rather than
being tacked onto cluster bring-up. Come back for that once the cluster
here is confirmed healthy.
